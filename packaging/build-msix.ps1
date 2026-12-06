# Builds the Microsoft Store package: publish\Quadrant_<version>.msixbundle (x64 + ARM64).
# Usage:  .\packaging\build-msix.ps1 -Version 0.1.5
# The bundle is unsigned on purpose: the Microsoft Store signs it when you upload it.
param(
    [Parameter(Mandatory = $true)][string]$Version   # Major.Minor.Build, e.g. 0.1.5
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$pkgVersion = "$Version.0"   # the Store requires the 4th number to be 0
$identity = Get-Content "$PSScriptRoot\store-identity.json" -Raw | ConvertFrom-Json

# makeappx.exe ships with the Windows SDK (preinstalled on GitHub's Windows runners).
$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" |
    Sort-Object FullName | Select-Object -Last 1
if (-not $makeappx) { throw "makeappx.exe not found. Install the Windows SDK." }

$work = Join-Path $root "publish\msix-work"
$packages = Join-Path $work "packages"
Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
New-Item $packages -ItemType Directory -Force | Out-Null

foreach ($arch in @("x64", "arm64")) {
    $dir = Join-Path $work $arch
    dotnet publish "$root\src\Quadrant\Quadrant.csproj" -c Release -r "win-$arch" --self-contained true `
        -p:Version=$Version -o $dir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $arch" }

    Copy-Item "$PSScriptRoot\Assets" (Join-Path $dir "Assets") -Recurse
    (Get-Content "$PSScriptRoot\AppxManifest.xml" -Raw).
        Replace('$IDENTITY_NAME$', $identity.IdentityName).
        Replace('$PUBLISHER$', $identity.Publisher).
        Replace('$PUBLISHER_DISPLAY_NAME$', $identity.PublisherDisplayName).
        Replace('$VERSION$', $pkgVersion).
        Replace('$ARCH$', $arch) | Set-Content (Join-Path $dir "AppxManifest.xml") -Encoding utf8

    & $makeappx.FullName pack /d $dir /p (Join-Path $packages "Quadrant_${pkgVersion}_$arch.msix") /o
    if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed for $arch" }
}

$bundle = Join-Path $root "publish\Quadrant_$pkgVersion.msixbundle"
& $makeappx.FullName bundle /d $packages /p $bundle /bv $pkgVersion /o
if ($LASTEXITCODE -ne 0) { throw "makeappx bundle failed" }
Write-Host "`nStore package: $bundle" -ForegroundColor Green
