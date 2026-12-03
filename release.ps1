# Builds the self-contained Windows release and zips it.
# Usage: .\release.ps1 [-Version 1.0.0] [-OutDir artifacts]
# Result: <OutDir>\CherryDungeons-<Version>-win-x64.zip with CherryCollector.exe, the native .dll files,
# the Content folder (textures as .xnb, level maps as .txt) and the Licenses folder (the terms of the assets
# and libraries in the zip). Unzip anywhere and run CherryCollector.exe.
param(
    # Becomes part of the file name, so only letters, digits, dots and dashes
    [ValidatePattern('^[0-9A-Za-z][0-9A-Za-z.-]*$')]
    [string]$Version = "dev",
    [string]$OutDir = "artifacts"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "Project1\Project1\CherryCollector.csproj"
$out = if ([System.IO.Path]::IsPathRooted($OutDir)) { $OutDir } else { Join-Path $root $OutDir }
$publishDir = Join-Path $out "publish"
$zip = Join-Path $out "CherryDungeons-$Version-win-x64.zip"

# Start clean: no old zip left behind when this run fails, and no old files in the new one. The content builder
# keeps the output of assets that were renamed or removed, so its (git-ignored) build folders are made again too
$content = Join-Path $root "Project1\Project1\Content"
foreach ($old in $publishDir, $zip, "$content\bin", "$content\obj") {
    if (Test-Path $old) { Remove-Item $old -Recurse -Force }
}
New-Item -ItemType Directory -Path $out -Force | Out-Null

# The single file holds the game and the .NET runtime. The MonoGame native libraries (SDL2.dll, openal.dll)
# and Content stay as files next to it: with IncludeNativeLibrariesForSelfExtract MonoGame cannot find
# SDL2.dll ("Failed to load library: SDL2.dll"), because it looks next to the exe.
dotnet publish $project -c Release -r win-x64 --self-contained `
    -p:PublishSingleFile=true -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# Nothing to hand out but the exe, its native libraries and the content (no .pdb)
Get-ChildItem $publishDir -File | Where-Object { $_.Name -ne "CherryCollector.exe" -and $_.Extension -ne ".dll" } | Remove-Item -Force

if (-not (Test-Path (Join-Path $publishDir "CherryCollector.exe"))) { throw "CherryCollector.exe is missing" }
if (-not (Test-Path (Join-Path $publishDir "Content\Levels\level1.txt"))) { throw "Content\Levels is missing" }

# The license texts have to travel with the assets: upheaval.txt stays, unchanged, with the font
$licenses = Join-Path $publishDir "Licenses"
function Add-License([string]$name, [string[]]$files) {
    if (-not $files) { throw "No license text found for $name" }
    $target = New-Item -ItemType Directory -Path (Join-Path $licenses $name) -Force
    Copy-Item -LiteralPath $files -Destination $target.FullName
}
$sprites = Join-Path $root "Resources\Sprites"
Add-License "Upheaval font" "$sprites\upheaval.txt"
Add-License "Snail" "$sprites\Snail_Char\Credits.txt"
Add-License "Hana Caraka character" "$sprites\Hana Caraka - Base Character [sample]\Read Me.txt"

# The libraries: their texts come with the NuGet packages the publish just used
$packages = (dotnet nuget locals global-packages --list) -replace '^.*global-packages:\s*', ''
foreach ($library in @(
        @("SDL2", "monogame.library.sdl"),
        @("OpenAL Soft", "monogame.library.openal"),
        @(".NET runtime", "microsoft.netcore.app.runtime.win-x64"))) {
    $newest = Get-ChildItem (Join-Path $packages $library[1]) -Directory | Sort-Object LastWriteTime | Select-Object -Last 1
    Add-License $library[0] (Get-ChildItem $newest.FullName -File |
        Where-Object { $_.Name -match '^(LICENSE|THIRD-PARTY-NOTICES)' } | ForEach-Object { $_.FullName })
}

Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zip
Write-Host "Release zip: $zip"
