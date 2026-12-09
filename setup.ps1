# Installs BepInEx 5.4.23.6 (win_x64) into the Flight of Nova folder.
#
# Usage: .\setup.ps1 [-Override C:\path\to\FlightOfNova]
# NOTE: if the game lives under Program Files, run this PowerShell as Administrator.
param([string]$Override)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'tools\find-gamedir.ps1')

$gameDir = Find-GameDir -Override $Override
if (-not $gameDir) {
    Write-Host 'Could not find Flight of Nova.'
    Write-Host 'Set $env:NOVA_GAME_DIR or pass -Override C:\path\to\FlightOfNova and re-run.'
    exit 1
}
Write-Host "Game folder: $gameDir"

if (-not (Test-Path (Join-Path $gameDir 'FlightOfNova_Data\Managed\Assembly-CSharp.dll'))) {
    Write-Host "ERROR: '$gameDir' does not look like a Flight of Nova install."
    exit 1
}

if (Test-Path (Join-Path $gameDir 'BepInEx\core\BepInEx.dll')) {
    Write-Host 'BepInEx is already installed - nothing to do.'
} else {
    $version = '5.4.23.6'
    $url = "https://github.com/BepInEx/BepInEx/releases/download/v$version/BepInEx_win_x64_$version.zip"
    $zip = Join-Path $env:TEMP "BepInEx_$version.zip"
    Write-Host "Downloading BepInEx $version ..."
    Invoke-WebRequest -Uri $url -OutFile $zip
    Write-Host "Extracting into $gameDir ..."
    Expand-Archive -Path $zip -DestinationPath $gameDir -Force
    Remove-Item $zip
}

New-Item -ItemType Directory -Force -Path (Join-Path $gameDir 'BepInEx\plugins') | Out-Null
Write-Host ''
Write-Host 'Setup complete.'
Write-Host 'Next: .\build.ps1, then launch the game and watch BepInEx\LogOutput.log'