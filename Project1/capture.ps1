# Runs the scripted capture demo and lists the screenshots it made.
# Usage: .\capture.ps1 [outDir] [-Script name]
#   outDir  where the PNGs go (default: captures)
#   -Script one of: tour (default), level1..levelN, stomp, pause, menus; "list" prints the names
param([string]$OutDir = "captures", [string]$Script = "tour")

$project = Join-Path $PSScriptRoot "Project1\CherryCollector.csproj"

if ($Script -eq "list") {
    dotnet run --project $project -- --script list
    exit $LASTEXITCODE
}

dotnet run --project $project -- --capture $OutDir --script $Script
$code = $LASTEXITCODE

if (Test-Path $OutDir) { Get-ChildItem $OutDir | Select-Object Name, Length | Out-Host }
exit $code
