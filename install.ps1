# Installs BepInEx (Windows x64) and the Pace Notes mod into art of rally, and generates the voice pack.
# Easiest: double-click install.bat. Or:
#   powershell -ExecutionPolicy Bypass -File install.ps1 [-GameDir "D:\Games\art of rally"]
param([string]$GameDir = "")
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot

$BepInExVersion = "5.4.23.6"
$BepInExZipName = "BepInEx_win_x64_$BepInExVersion.zip"
$BepInExUrl = "https://github.com/BepInEx/BepInEx/releases/download/v$BepInExVersion/$BepInExZipName"
$BepInExSha256 = "6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755"

function Test-GameDir([string]$dir) {
    return $dir -and (Test-Path (Join-Path $dir "artofrally.exe"))
}

function Find-GameDir {
    $candidates = @()
    # Steam: main install plus every library folder.
    foreach ($key in "HKCU:\Software\Valve\Steam", "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam") {
        $steam = (Get-ItemProperty -Path $key -ErrorAction SilentlyContinue)
        $steamPath = if ($steam.SteamPath) { $steam.SteamPath } else { $steam.InstallPath }
        if (-not $steamPath) { continue }
        $candidates += Join-Path $steamPath "steamapps\common\artofrally"
        $vdf = Join-Path $steamPath "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $candidates += Join-Path ($m.Groups[1].Value -replace '\\\\', '\') "steamapps\common\artofrally"
            }
        }
    }
    # GOG and Epic default locations.
    $candidates += "C:\Program Files (x86)\GOG Galaxy\Games\art of rally"
    $candidates += "C:\GOG Games\art of rally"
    $candidates += "C:\Program Files\Epic Games\ArtOfRally"
    foreach ($c in $candidates) { if (Test-GameDir $c) { return (Resolve-Path $c).Path } }
    return $null
}

if (-not (Test-GameDir $GameDir)) {
    if ($GameDir) { Write-Warning "artofrally.exe not found in $GameDir" }
    $GameDir = Find-GameDir
}
if (-not $GameDir) {
    $GameDir = Read-Host "Could not find art of rally. Paste the game folder (the one containing artofrally.exe)"
    $GameDir = $GameDir.Trim('"')
    if (-not (Test-GameDir $GameDir)) { throw "artofrally.exe not found in $GameDir" }
}
Write-Host "Game folder: $GameDir"

# Plugin files: release layout (next to this script) or a local build (dist\).
$pluginSource = Join-Path $here "ArtOfRallyPaceNotes"
if (-not (Test-Path (Join-Path $pluginSource "ArtOfRallyPaceNotes.dll"))) {
    $pluginSource = Join-Path $here "dist\ArtOfRallyPaceNotes"
}
if (-not (Test-Path (Join-Path $pluginSource "ArtOfRallyPaceNotes.dll"))) {
    throw "ArtOfRallyPaceNotes.dll not found. Download a release zip, or build the project first."
}

# BepInEx.
if (-not (Test-Path (Join-Path $GameDir "BepInEx\core\BepInEx.Preloader.dll"))) {
    $zip = Join-Path $here "vendor\$BepInExZipName"
    if (-not (Test-Path $zip)) {
        $zip = Join-Path $env:TEMP $BepInExZipName
        Write-Host "Downloading BepInEx $BepInExVersion..."
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri $BepInExUrl -OutFile $zip -UseBasicParsing
    }
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
    if ($hash -ne $BepInExSha256) { throw "BepInEx download checksum mismatch ($hash)" }
    Expand-Archive -Path $zip -DestinationPath $GameDir -Force
    Write-Host "Installed BepInEx into $GameDir"
} else {
    Write-Host "BepInEx already installed, leaving it as is."
}

# The Unity Mod Manager version of this mod would draw a second set of notes.
$umm = Join-Path $GameDir "Mods\PaceNotes"
if (Test-Path $umm) {
    Write-Warning "The original Unity Mod Manager version is installed at $umm. Disable it in UMM to avoid duplicate notes."
}

# Mod files (copied over the top, so custom sets you added are kept).
$pluginDir = Join-Path $GameDir "BepInEx\plugins\ArtOfRallyPaceNotes"
New-Item -ItemType Directory -Force -Path $pluginDir | Out-Null
Copy-Item -Path (Join-Path $pluginSource "*") -Destination $pluginDir -Recurse -Force
$legacy = Join-Path $pluginDir "PaceNoteConfigs\default\finland_noormarkku.csv"
$demo = Join-Path $pluginSource "PaceNoteConfigs\demo\finland_noormarkku.csv"
if ((Test-Path $legacy) -and (Test-Path $demo) -and ((Get-FileHash $legacy).Hash -eq (Get-FileHash $demo).Hash)) {
    Remove-Item $legacy
}
Write-Host "Installed mod to: $pluginDir"

# Voice pack, generated with Windows' own text-to-speech (kept if you already have one).
$voiceDir = Join-Path $pluginDir "VoicePacks\default"
if (-not (Get-ChildItem -Path $voiceDir -Filter *.wav -ErrorAction SilentlyContinue)) {
    $makeVoices = Join-Path $here "tools\make_voices.ps1"
    try {
        & $makeVoices -OutDir $voiceDir
    } catch {
        Write-Warning "Could not generate the voice pack: $($_.Exception.Message). Notes will still show on screen."
    }
} else {
    Write-Host "Voice pack already present, keeping it."
}

Write-Host ""
Write-Host "Done. Start art of rally normally (no launch options needed on Windows)."
Write-Host "Press Ctrl+F10 in game for Pace Notes settings. Log: $GameDir\BepInEx\LogOutput.log"
