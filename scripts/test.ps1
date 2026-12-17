#Requires -Version 5.1
<#
.SYNOPSIS
  Backend unit/integration tests, frontend unit tests, lint and format checks.
.NOTES
  TRD 30.3 / IMP-048. Playwright is run separately. Exits non-zero on first failure.
#>
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Root = Split-Path -Parent $PSScriptRoot
$Frontend = Join-Path $Root 'frontend'
$Solution = Join-Path $Root 'backend\CivicPulse.slnx'

Write-Host '==> dotnet test'
dotnet test $Solution --nologo
if ($LASTEXITCODE -ne 0) {
  throw "dotnet test failed with exit code $LASTEXITCODE"
}

Write-Host '==> dotnet format --verify-no-changes'
dotnet format $Solution --verify-no-changes
if ($LASTEXITCODE -ne 0) {
  throw "dotnet format --verify-no-changes failed with exit code $LASTEXITCODE"
}

Push-Location $Frontend
try {
  Write-Host '==> ng test'
  npx --no-install ng test
  if ($LASTEXITCODE -ne 0) {
    throw "ng test failed with exit code $LASTEXITCODE"
  }

  Write-Host '==> eslint'
  npm run lint
  if ($LASTEXITCODE -ne 0) {
    throw "npm run lint failed with exit code $LASTEXITCODE"
  }

  Write-Host '==> prettier --check'
  npm run format:check
  if ($LASTEXITCODE -ne 0) {
    throw "prettier --check failed with exit code $LASTEXITCODE"
  }
}
finally {
  Pop-Location
}

Write-Host 'test.ps1 completed successfully.'
