# Resets the civicpulse_e2e schema for Playwright (TRD §27.6 / IMP-101).
# Uses the civicpulse_app login path; does not print secrets.

$ErrorActionPreference = 'Stop'

$schema = if ($env:CIVICPULSE_E2E_SCHEMA) { $env:CIVICPULSE_E2E_SCHEMA } else { 'civicpulse_e2e' }
$loginPath = if ($env:CIVICPULSE_MYSQL_LOGIN_PATH) { $env:CIVICPULSE_MYSQL_LOGIN_PATH } else { 'civicpulse_app' }

Write-Host "Dropping and recreating schema '$schema' via login-path '$loginPath'..."

$sql = @"
DROP DATABASE IF EXISTS ``$schema``;
CREATE DATABASE ``$schema`` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_as_ci;
"@

$sql | mysql --login-path=$loginPath
if ($LASTEXITCODE -ne 0) {
  throw "mysql reset failed with exit code $LASTEXITCODE"
}

Write-Host "Schema '$schema' is empty and ready for migrations / Playwright."
