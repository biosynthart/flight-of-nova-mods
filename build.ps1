# Builds the NovaExplorer plugin and deploys it into the game's BepInEx/plugins folder.
#
# Usage: .\build.ps1 [-Override C:\path\to\FlightOfNova]
param([string]$Override)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
. (Join-Path $PSScriptRoot 'tools\find-gamedir.ps1')

$gameDir = Find-GameDir -Override $Override
if (-not $gameDir) {
    Write-Host 'Could not find Flight of Nova.'
    Write-Host 'Set $env:NOVA_GAME_DIR or pass -Override C:\path\to\FlightOfNova and re-run.'
    exit 1
}

if (-not (Test-Path (Join-Path $gameDir 'BepInEx\core\BepInEx.dll'))) {
    Write-Host "BepInEx is not installed in '$gameDir' - run .\setup.ps1 first."
    exit 1
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host 'ERROR: .NET SDK not found. Install it from https://dotnet.microsoft.com/download'
    exit 1
}

dotnet build plugin -c Release "-p:GameDir=$gameDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host ''
Write-Host "Deployed to: $gameDir\BepInEx\plugins\"
Write-Host "Launch the game, then check: $gameDir\BepInEx\LogOutput.log"