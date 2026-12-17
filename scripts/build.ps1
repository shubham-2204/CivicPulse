#Requires -Version 5.1
<#
.SYNOPSIS
  Production SPA build, copy into Api wwwroot, then backend Release build.
.NOTES
  TRD 30.3 / IMP-048. Exits non-zero on the first failure. Zero warnings required.
#>
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$Root = Split-Path -Parent $PSScriptRoot
$Frontend = Join-Path $Root 'frontend'
$SpaDist = Join-Path $Frontend 'dist\frontend\browser'
$Wwwroot = Join-Path $Root 'backend\src\CivicPulse.Api\wwwroot'
$Solution = Join-Path $Root 'backend\CivicPulse.slnx'

Write-Host '==> ng build (production)'
Push-Location $Frontend
try {
  npx --no-install ng build --configuration=production
  if ($LASTEXITCODE -ne 0) {
    throw "ng build failed with exit code $LASTEXITCODE"
  }
}
finally {
  Pop-Location
}

if (-not (Test-Path -LiteralPath (Join-Path $SpaDist 'index.html'))) {
  throw "SPA build output missing: $SpaDist\index.html"
}

Write-Host "==> copy SPA -> $Wwwroot"
if (Test-Path -LiteralPath $Wwwroot) {
  Remove-Item -LiteralPath $Wwwroot -Recurse -Force
}
New-Item -ItemType Directory -Path $Wwwroot | Out-Null
Copy-Item -Path (Join-Path $SpaDist '*') -Destination $Wwwroot -Recurse -Force

Write-Host '==> dotnet build (Release, warnings as errors)'
dotnet build $Solution -c Release -warnaserror --nologo
if ($LASTEXITCODE -ne 0) {
  throw "dotnet build failed with exit code $LASTEXITCODE"
}

Write-Host 'build.ps1 completed successfully.'
