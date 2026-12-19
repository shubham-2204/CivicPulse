# CivicPulse - Phase 2 DBO-06 database identity separation (run by the OWNER in PowerShell).
# - Prompts ONCE (hidden) for the local MySQL root password; never prints or logs any password or secret.
# - Preserves the live `civicpulse` schema, all 3 live user accounts, 0 complaints, and existing user-secrets
#   (Security:FingerprintKey, Security:SessionSigningKey, ConnectionStrings:Default, Admin:*, LocalDemo:Password).
# - Step 1: Creates/updates 'civicpulse_migrator'@'localhost' with schema-scoped DDL+DML privileges only
#           (no ALL PRIVILEGES, no global privileges, no GRANT OPTION).
# - Step 2: Stores ConnectionStrings:Migration (CivicPulse.Api) and Tests:MigrationConnectionString
#           (CivicPulse.IntegrationTests) in local dotnet user-secrets.
# - Step 3: Verifies 'civicpulse_migrator'@'localhost' connectivity and DDL capability BEFORE modifying
#           'civicpulse_app'@'localhost'.
# - Step 4: Replaces ALL PRIVILEGES on 'civicpulse_app'@'localhost' with SELECT, INSERT, UPDATE, DELETE only
#           (no DDL, no global privileges, no GRANT OPTION, password unchanged).
# - Step 5: Verifies 'civicpulse_app'@'localhost' connectivity, prints non-sensitive SHOW GRANTS, and confirms
#           the 3 live accounts and 0 complaints remain intact.

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $repoRoot 'backend\src\CivicPulse.Api\CivicPulse.Api.csproj'
$testProject = Join-Path $repoRoot 'backend\tests\CivicPulse.IntegrationTests\CivicPulse.IntegrationTests.csproj'
$mysqlExe = 'C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe'
if (-not (Test-Path $mysqlExe)) {
    $mysqlExe = 'mysql'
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
    $provisionMigratorSql | & $mysqlExe -u root -h 127.0.0.1 -P 3306 --protocol=TCP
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
CREATE TABLE IF NOT EXISTS ``_dbo06_setup_probe`` (id INT NOT NULL PRIMARY KEY);
DROP TABLE ``_dbo06_setup_probe``;
"@
    $migratorProbeSql | & $mysqlExe -u civicpulse_migrator -h 127.0.0.1 -P 3306 --protocol=TCP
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
    $narrowRuntimeSql | & $mysqlExe -u root -h 127.0.0.1 -P 3306 --protocol=TCP
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to narrow grants for civicpulse_app@localhost (exit code $LASTEXITCODE)."
    }

    Write-Host 'Step 5/5: Verifying SHOW GRANTS and live civicpulse baseline integrity...'
    & $mysqlExe -u root -h 127.0.0.1 -P 3306 --protocol=TCP -e "SHOW GRANTS FOR 'civicpulse_migrator'@'localhost'; SHOW GRANTS FOR 'civicpulse_app'@'localhost';"
    if ($LASTEXITCODE -ne 0) {
        throw 'Failed to read SHOW GRANTS.'
    }

    Remove-Item Env:\MYSQL_PWD -ErrorAction SilentlyContinue
    & $mysqlExe --login-path=civicpulse_app --protocol=TCP civicpulse -e "SELECT CURRENT_USER() AS runtime_user, (SELECT COUNT(*) FROM users) AS user_count, (SELECT COUNT(*) FROM complaints) AS complaint_count;"
    if ($LASTEXITCODE -ne 0) {
        throw 'Runtime login-path verification failed.'
    }

    Write-Host 'DBO-06 database account separation completed and verified. Tell the assistant in chat that setup-db-accounts.ps1 succeeded.'
}
finally {
    Remove-Item Env:\MYSQL_PWD -ErrorAction SilentlyContinue
    if ($bstr -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
    Remove-Variable rootPlain, migratorPass, apiMigrationConn, testMigrationConn, provisionMigratorSql, narrowRuntimeSql, secureRoot -ErrorAction SilentlyContinue
}
