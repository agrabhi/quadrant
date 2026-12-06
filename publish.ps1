# Builds standalone Quadrant.exe files that run on any Windows 10/11 PC
# (no .NET install needed on the target machine).
# Usage:  .\publish.ps1
$ErrorActionPreference = "Stop"
foreach ($rid in @("win-x64", "win-arm64")) {
    dotnet publish src/Quadrant/Quadrant.csproj -c Release -r $rid `
        --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -o "publish/$rid"
}
Write-Host "`nDone. Your exe files are in:" -ForegroundColor Green
Get-ChildItem publish -Recurse -Filter Quadrant.exe | ForEach-Object { "  " + $_.FullName }
