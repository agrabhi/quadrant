# Installs the Store package (.msixbundle) on this PC for testing, without signing it.
# Requires Developer Mode: Settings -> System -> For developers -> Developer Mode = On.
#
# Usage (PowerShell, from the repo folder or anywhere):
#   .\packaging\test-install.ps1 -Bundle "$HOME\Downloads\Quadrant_0.1.8.0.msixbundle"
#   .\packaging\test-install.ps1 -Uninstall
param(
    [string]$Bundle,
    [switch]$Uninstall
)
$ErrorActionPreference = "Stop"
$packageName = "TambarkCreekSolutions.QuadrantWindowManager"
$testDir = Join-Path $env:LOCALAPPDATA "QuadrantPackageTest"

# Quit any running copy first (the app allows only one instance).
Get-Process Quadrant -ErrorAction SilentlyContinue | Stop-Process -Force

# Remove any earlier test or Store install of the package.
Get-AppxPackage $packageName | ForEach-Object {
    Write-Host "Removing installed package $($_.PackageFullName)"
    Remove-AppxPackage $_.PackageFullName
}
if ($Uninstall) {
    Remove-Item $testDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Uninstalled." -ForegroundColor Green
    return
}

if (-not $Bundle -or -not (Test-Path $Bundle)) { throw "Pass -Bundle with the path to the .msixbundle file." }

# A bundle and the packages inside it are zip files: pull out the package for this PC's architecture.
$arch = if ($env:PROCESSOR_ARCHITECTURE -eq "ARM64") { "arm64" } else { "x64" }
Remove-Item $testDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item $testDir -ItemType Directory | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
$bundleDir = Join-Path $testDir "bundle"
[System.IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path $Bundle), $bundleDir)
$msix = Get-ChildItem $bundleDir -Filter "*_$arch.msix" | Select-Object -First 1
if (-not $msix) { throw "No $arch package found inside the bundle." }
$appDir = Join-Path $testDir "app"
[System.IO.Compression.ZipFile]::ExtractToDirectory($msix.FullName, $appDir)

# Register the unpacked package (works unsigned when Developer Mode is on).
Add-AppxPackage -Register (Join-Path $appDir "AppxManifest.xml")
Write-Host "`nInstalled $($msix.Name) for testing." -ForegroundColor Green
Write-Host "Open it from the Start menu: 'Quadrant Window Manager'."
Write-Host "Remove it later with:  .\packaging\test-install.ps1 -Uninstall"
