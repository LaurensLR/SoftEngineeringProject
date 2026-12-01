# Runs the scripted capture demo and lists the screenshots it made.
# Usage: .\capture.ps1 [outDir]   (default outDir: captures)
param([string]$OutDir = "captures")

$project = Join-Path $PSScriptRoot "Project1\CherryCollector.csproj"
dotnet run --project $project -- --capture $OutDir
$code = $LASTEXITCODE

if (Test-Path $OutDir) { Get-ChildItem $OutDir | Select-Object Name, Length }
exit $code
