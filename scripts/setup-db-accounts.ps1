#Requires -Version 5.1
<#
.SYNOPSIS
  Separates the CivicPulse database identities: a schema-scoped migration account and a DML-only
  runtime account.
.DESCRIPTION
  Run once per developer machine, in PowerShell, by someone who knows the local MySQL root password.
  The root password is prompted for once (hidden). No password or secret is printed or logged.

  Step 1: Creates or updates 'civicpulse_migrator'@'localhost' with DDL and DML privileges on the
          civicpulse, civicpulse_test and civicpulse_e2e schemas only (no global privileges, no GRANT OPTION).
  Step 2: Stores ConnectionStrings:Migration (CivicPulse.Api) and Tests:MigrationConnectionString
          (CivicPulse.IntegrationTests) in local dotnet user-secrets.
  Step 3: Verifies that the migration account can connect and run DDL BEFORE the runtime account is changed.
  Step 4: Replaces the privileges of 'civicpulse_app'@'localhost' with SELECT, INSERT, UPDATE and DELETE
          (no DDL, no global privileges, no GRANT OPTION; the password is not changed).
  Step 5: Prints the grants of both accounts and checks that the runtime account can still read the
          civicpulse schema.

  Existing data and the other user-secrets are left untouched.
.PARAMETER MySqlExe
  Path of the MySQL command-line client. Defaults to the MySQL 8.4 install folder, or to 'mysql' on
  the PATH when that folder does not exist.
.PARAMETER RuntimeLoginPath
  mysql_config_editor login path of the runtime account, used for the final read check.
#>
param(
    [string]$MySqlExe,
    [string]$RuntimeLoginPath = 'civicpulse_app'
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $repoRoot 'backend\src\CivicPulse.Api\CivicPulse.Api.csproj'
$testProject = Join-Path $repoRoot 'backend\tests\CivicPulse.IntegrationTests\CivicPulse.IntegrationTests.csproj'
if ([string]::IsNullOrWhiteSpace($MySqlExe)) {
    $MySqlExe = 'C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe'
    if (-not (Test-Path $MySqlExe)) {
        $MySqlExe = 'mysql'
    }
}

$secureRoot = Read-Host 'Enter MySQL root@localhost password (hidden)' -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureRoot)
$rootPlain = $null
$migratorPass = $null

try {
    $rootPlain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    if ([string]::IsNullOrWhiteSpace($rootPlain)) {
        throw 'MySQL root password cannot be empty.'
    }

    # Generate a 24-byte (48 hex character) random password for civicpulse_migrator (safe in SQL & connection strings).
    $bytes = New-Object byte[] 24
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $migratorPass = ([System.BitConverter]::ToString($bytes)).Replace('-', '')

    Write-Host 'Step 1/5: Provisioning schema-scoped migration account civicpulse_migrator@localhost...'
    $env:MYSQL_PWD = $rootPlain
    $provisionMigratorSql = @"
CREATE USER IF NOT EXISTS 'civicpulse_migrator'@'localhost' IDENTIFIED BY '$migratorPass';
ALTER USER 'civicpulse_migrator'@'localhost' IDENTIFIED BY '$migratorPass';
REVOKE ALL PRIVILEGES, GRANT OPTION FROM 'civicpulse_migrator'@'localhost';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, DROP, INDEX, REFERENCES ON ``civicpulse``.* TO 'civicpulse_migrator'@'localhost';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, DROP, INDEX, REFERENCES ON ``civicpulse_test``.* TO 'civicpulse_migrator'@'localhost';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, DROP, INDEX, REFERENCES ON ``civicpulse_e2e``.* TO 'civicpulse_migrator'@'localhost';
FLUSH PRIVILEGES;
"@
    $provisionMigratorSql | & $MySqlExe -u root -h 127.0.0.1 -P 3306 --protocol=TCP
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to provision civicpulse_migrator@localhost (exit code $LASTEXITCODE)."
    }

    Write-Host 'Step 2/5: Storing ConnectionStrings:Migration and Tests:MigrationConnectionString in local User Secrets...'
    $apiMigrationConn = "Server=127.0.0.1;Port=3306;Database=civicpulse;User ID=civicpulse_migrator;Password=$migratorPass;CharSet=utf8mb4"
    $testMigrationConn = "Server=127.0.0.1;Port=3306;Database=civicpulse_test;User ID=civicpulse_migrator;Password=$migratorPass;CharSet=utf8mb4"

    dotnet user-secrets set 'ConnectionStrings:Migration' $apiMigrationConn --project $apiProject | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw 'Failed to set ConnectionStrings:Migration in CivicPulse.Api user-secrets.'
    }

    dotnet user-secrets set 'Tests:MigrationConnectionString' $testMigrationConn --project $testProject | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw 'Failed to set Tests:MigrationConnectionString in CivicPulse.IntegrationTests user-secrets.'
    }

    Write-Host 'Step 3/5: Testing civicpulse_migrator@localhost BEFORE modifying civicpulse_app@localhost...'
    $env:MYSQL_PWD = $migratorPass
    $migratorProbeSql = @"
SELECT COUNT(*) AS migration_history_rows FROM ``civicpulse``.``__EFMigrationsHistory``;
USE ``civicpulse_test``;
CREATE TABLE IF NOT EXISTS ``_setup_probe`` (id INT NOT NULL PRIMARY KEY);
DROP TABLE ``_setup_probe``;
"@
    $migratorProbeSql | & $MySqlExe -u civicpulse_migrator -h 127.0.0.1 -P 3306 --protocol=TCP
    if ($LASTEXITCODE -ne 0) {
        throw 'civicpulse_migrator verification failed; civicpulse_app@localhost was NOT modified.'
    }

    Write-Host 'Step 4/5: Narrowing civicpulse_app@localhost to DML-only privileges (SELECT, INSERT, UPDATE, DELETE)...'
    $env:MYSQL_PWD = $rootPlain
    $narrowRuntimeSql = @"
REVOKE ALL PRIVILEGES ON ``civicpulse``.* FROM 'civicpulse_app'@'localhost';
REVOKE ALL PRIVILEGES ON ``civicpulse_test``.* FROM 'civicpulse_app'@'localhost';
REVOKE ALL PRIVILEGES ON ``civicpulse_e2e``.* FROM 'civicpulse_app'@'localhost';
GRANT SELECT, INSERT, UPDATE, DELETE ON ``civicpulse``.* TO 'civicpulse_app'@'localhost';
GRANT SELECT, INSERT, UPDATE, DELETE ON ``civicpulse_test``.* TO 'civicpulse_app'@'localhost';
GRANT SELECT, INSERT, UPDATE, DELETE ON ``civicpulse_e2e``.* TO 'civicpulse_app'@'localhost';
FLUSH PRIVILEGES;
"@
    $narrowRuntimeSql | & $MySqlExe -u root -h 127.0.0.1 -P 3306 --protocol=TCP
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to narrow grants for civicpulse_app@localhost (exit code $LASTEXITCODE)."
    }

    Write-Host 'Step 5/5: Verifying SHOW GRANTS and runtime read access...'
    & $MySqlExe -u root -h 127.0.0.1 -P 3306 --protocol=TCP -e "SHOW GRANTS FOR 'civicpulse_migrator'@'localhost'; SHOW GRANTS FOR 'civicpulse_app'@'localhost';"
    if ($LASTEXITCODE -ne 0) {
        throw 'Failed to read SHOW GRANTS.'
    }

    Remove-Item Env:\MYSQL_PWD -ErrorAction SilentlyContinue
    & $MySqlExe --login-path=$RuntimeLoginPath --protocol=TCP civicpulse -e "SELECT CURRENT_USER() AS runtime_user, (SELECT COUNT(*) FROM users) AS user_count, (SELECT COUNT(*) FROM complaints) AS complaint_count;"
    if ($LASTEXITCODE -ne 0) {
        throw 'Runtime login-path verification failed.'
    }

    Write-Host 'Database account separation completed and verified.'
}
finally {
    Remove-Item Env:\MYSQL_PWD -ErrorAction SilentlyContinue
    if ($bstr -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
    Remove-Variable rootPlain, migratorPass, apiMigrationConn, testMigrationConn, provisionMigratorSql, narrowRuntimeSql, secureRoot -ErrorAction SilentlyContinue
}
