<#
.SYNOPSIS
  Builds, tests and packages OUROBOROS: self-contained publish, Inno Setup installer, SHA-256 hashes.
.EXAMPLE
  ./build.ps1                      # version from Directory.Build.props
  ./build.ps1 -Iscc "C:\path\ISCC.exe"
#>
param(
    [string]$Iscc = "",
    [switch]$SkipTests
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version
Write-Host "OUROBOROS $version"

if (-not $SkipTests) {
    dotnet test tests/Ouroboros.Core.Tests -c Release
    if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
}

$publish = Join-Path $PSScriptRoot 'artifacts\publish'
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish src/Ouroboros.App -c Release -o $publish
if ($LASTEXITCODE -ne 0) { throw "Publish failed" }
Get-ChildItem $publish -Filter *.pdb | Remove-Item

if (-not $Iscc) {
    $candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "$env:USERPROFILE\toolchains\InnoSetup6\ISCC.exe"
    )
    $Iscc = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $Iscc) { throw "Inno Setup 6 (ISCC.exe) not found. Install it or pass -Iscc." }

& $Iscc "/DAppVersion=$version" "/DPublishDir=$publish" "/DOutDir=$PSScriptRoot\artifacts" installer\OUROBOROS.iss
if ($LASTEXITCODE -ne 0) { throw "Installer build failed" }

$setup = Join-Path $PSScriptRoot "artifacts\OUROBOROS-Setup-$version.exe"
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash
"$hash  OUROBOROS-Setup-$version.exe" | Set-Content -Encoding ascii "$setup.sha256"
Write-Host "Installer: $setup"
Write-Host "SHA-256:   $hash"
