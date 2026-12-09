# Shared helper (dot-source this from setup.ps1 / build.ps1).
#
#   Find-GameDir [-Override C:\path\to\FlightOfNova]
#
# Returns the Flight of Nova install directory, or $null if not found.

function Find-GameDir {
    param([string]$Override)

    $candidates = New-Object System.Collections.Generic.List[string]
    if ($env:NOVA_GAME_DIR) { $candidates.Add($env:NOVA_GAME_DIR) }
    if ($Override) { $candidates.Add($Override) }

    $steamRoots = New-Object System.Collections.Generic.List[string]
    $steamRoots.Add((Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps'))
    $steamRoots.Add((Join-Path $env:ProgramFiles 'Steam\steamapps'))

    # Extra libraries registered in Steam's libraryfolders.vdf
    foreach ($root in @($steamRoots)) {
        $vdf = Join-Path $root 'libraryfolders.vdf'
        if (Test-Path $vdf) {
            $paths = Select-String -Path $vdf -Pattern '"(/[^"]+)"' -AllMatches |
                ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value }
            foreach ($p in $paths) { $steamRoots.Add((Join-Path $p 'steamapps')) }
        }
    }

    foreach ($c in $candidates) {
        if (Test-Path $c) { return (Resolve-Path $c).Path }
    }
    foreach ($root in $steamRoots) {
        $c = Join-Path $root 'common\FlightOfNova'
        if (Test-Path $c) { return $c }
    }
    return $null
}