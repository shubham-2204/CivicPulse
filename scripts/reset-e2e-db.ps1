#Requires -Version 5.1
<#
.SYNOPSIS
  Drops and recreates the end-to-end test schema (civicpulse_e2e by default) for Playwright.
.DESCRIPTION
  Uses the civicpulse_migrator identity, which has DDL rights, and never prints secrets. Credentials come
  from the mysql_config_editor login path in CIVICPULSE_MYSQL_LOGIN_PATH when it is set, otherwise from
  ConnectionStrings:Migration in the CivicPulse.Api user-secrets (see scripts/setup-db-accounts.ps1).
  CIVICPULSE_E2E_SCHEMA overrides the schema name; only names ending in _e2e are accepted.
.PARAMETER MySqlExe
  Path of the MySQL command-line client. Defaults to the MySQL 8.4 install folder, or to 'mysql' on
  the PATH when that folder does not exist.
#>
param(
  [string]$MySqlExe
)

$ErrorActionPreference = 'Stop'

$schema = if ($env:CIVICPULSE_E2E_SCHEMA) { $env:CIVICPULSE_E2E_SCHEMA } else { 'civicpulse_e2e' }
if ($schema -cnotmatch '^[A-Za-z0-9_]+_e2e$') {
  throw "Refusing to reset schema '$schema': only schemas named like 'name_e2e' (letters, digits, underscores) may be dropped."
}

if ([string]::IsNullOrWhiteSpace($MySqlExe)) {
  $MySqlExe = 'C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe'
  if (-not (Test-Path $MySqlExe)) {
    $MySqlExe = 'mysql'
  }
}

$sql = @"
DROP DATABASE IF EXISTS ``$schema``;
CREATE DATABASE ``$schema`` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_as_ci;
"@

if ($env:CIVICPULSE_MYSQL_LOGIN_PATH) {
  Write-Host "Dropping and recreating schema '$schema' via login-path '$($env:CIVICPULSE_MYSQL_LOGIN_PATH)'..."
  $sql | & $MySqlExe --login-path=$($env:CIVICPULSE_MYSQL_LOGIN_PATH)
  if ($LASTEXITCODE -ne 0) {
    throw "mysql reset failed with exit code $LASTEXITCODE"
  }
}
else {
  $apiProject = Join-Path (Split-Path -Parent $PSScriptRoot) 'backend\src\CivicPulse.Api\CivicPulse.Api.csproj'
  $userSecretsId = ([xml](Get-Content -Raw -Path $apiProject)).Project.PropertyGroup.UserSecretsId |
    Where-Object { $_ } | Select-Object -First 1
  if ([string]::IsNullOrWhiteSpace($userSecretsId)) {
    throw "UserSecretsId was not found in $apiProject."
  }

  $secretsPath = Join-Path $env:APPDATA "Microsoft\UserSecrets\$userSecretsId\secrets.json"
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
    $sql | & $MySqlExe -u $dbUser -h $dbHost -P $dbPort --protocol=TCP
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
