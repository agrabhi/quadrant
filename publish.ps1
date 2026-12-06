# Builds standalone Quadrant.exe files that run on any Windows 10/11 PC
# (no .NET install needed on the target machine).
# Usage:  .\publish.ps1            (or .\publish.ps1 -Version 0.1.5)
param([string]$Version = "")
$ErrorActionPreference = "Stop"
$versionArg = if ($Version) { "-p:Version=$Version" } else { "-p:_Unused=1" }
foreach ($rid in @("win-x64", "win-arm64")) {
    dotnet publish src/Quadrant/Quadrant.csproj -c Release -r $rid `
        --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true $versionArg `
        -o "publish/$rid"
}
Write-Host "`nDone. Your exe files are in:" -ForegroundColor Green
Get-ChildItem publish -Recurse -Filter Quadrant.exe | ForEach-Object { "  " + $_.FullName }
