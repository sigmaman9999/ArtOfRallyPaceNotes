# Removes the Pace Notes mod. Add -All to also remove BepInEx.
#   powershell -ExecutionPolicy Bypass -File uninstall.ps1 -GameDir "C:\...\artofrally" [-All]
param([Parameter(Mandatory = $true)][string]$GameDir, [switch]$All)
Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $GameDir "BepInEx\plugins\ArtOfRallyPaceNotes")
Write-Host "Removed the Pace Notes mod."
if ($All) {
    foreach ($f in "BepInEx", "winhttp.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt") {
        Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $GameDir $f)
    }
    Write-Host "Removed BepInEx."
}
