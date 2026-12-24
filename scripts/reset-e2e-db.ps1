# Resets the civicpulse_e2e schema for Playwright (TRD §27.6 / IMP-101 / DBO-06).
# Uses the civicpulse_migrator identity (DDL rights); never prints secrets.

$ErrorActionPreference = 'Stop'

$schema = if ($env:CIVICPULSE_E2E_SCHEMA) { $env:CIVICPULSE_E2E_SCHEMA } else { 'civicpulse_e2e' }
if ($schema -cnotmatch '^[A-Za-z0-9_]+_e2e$') {
  throw "Refusing to reset schema '$schema': only schemas named like 'name_e2e' (letters, digits, underscores) may be dropped."
}

$mysqlExe = 'C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe'
if (-not (Test-Path $mysqlExe)) {
  $mysqlExe = 'mysql'
}

$sql = @"
DROP DATABASE IF EXISTS ``$schema``;
CREATE DATABASE ``$schema`` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_as_ci;
"@

if ($env:CIVICPULSE_MYSQL_LOGIN_PATH) {
  Write-Host "Dropping and recreating schema '$schema' via login-path '$($env:CIVICPULSE_MYSQL_LOGIN_PATH)'..."
  $sql | & $mysqlExe --login-path=$($env:CIVICPULSE_MYSQL_LOGIN_PATH)
  if ($LASTEXITCODE -ne 0) {
    throw "mysql reset failed with exit code $LASTEXITCODE"
  }
}
else {
  $secretsPath = Join-Path $env:APPDATA 'Microsoft\UserSecrets\civicpulse-api-7f3c9e2a-4b1d-4e8f-9c6a-2d5e8f1a0b3c\secrets.json'
  if (-not (Test-Path $secretsPath)) {
    throw "Migration credentials not found. Run scripts/setup-db-accounts.ps1 or set CIVICPULSE_MYSQL_LOGIN_PATH."
  }

  $secrets = Get-Content -Raw -Path $secretsPath | ConvertFrom-Json
  $migrationConn = $secrets.'ConnectionStrings:Migration'
  if ([string]::IsNullOrWhiteSpace($migrationConn)) {
    throw "ConnectionStrings:Migration is not set in CivicPulse.Api user-secrets. Run scripts/setup-db-accounts.ps1."
  }

  $parts = @{}
  foreach ($segment in ($migrationConn -split ';')) {
    if ($segment -match '^\s*([^=]+)=(.*)$') {
      $parts[$Matches[1].Trim().ToLowerInvariant()] = $Matches[2].Trim()
    }
  }

  $dbHost = if ($parts['server']) { $parts['server'] } else { '127.0.0.1' }
  $dbPort = if ($parts['port']) { $parts['port'] } else { '3306' }
  $dbUser = if ($parts['user id']) { $parts['user id'] } elseif ($parts['uid']) { $parts['uid'] } else { 'civicpulse_migrator' }

  Write-Host "Dropping and recreating schema '$schema' via migration account '$dbUser'..."
  try {
    $env:MYSQL_PWD = $parts['password']
    $sql | & $mysqlExe -u $dbUser -h $dbHost -P $dbPort --protocol=TCP
    if ($LASTEXITCODE -ne 0) {
      throw "mysql reset failed with exit code $LASTEXITCODE"
    }
  }
  finally {
    Remove-Item Env:\MYSQL_PWD -ErrorAction SilentlyContinue
    Remove-Variable migrationConn, parts, secrets -ErrorAction SilentlyContinue
  }
}

Write-Host "Schema '$schema' is empty and ready for migrations / Playwright."
