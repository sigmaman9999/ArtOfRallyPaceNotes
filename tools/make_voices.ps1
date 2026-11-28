# Generates a voice pack with Windows' built-in text-to-speech (run with Windows PowerShell 5.1).
# Usage: powershell -ExecutionPolicy Bypass -File tools\make_voices.ps1 -OutDir VoicePacks\default [-Voice "Microsoft George"] [-Rate 2]
param(
    [Parameter(Mandatory = $true)][string]$OutDir,
    [string]$Voice = "",
    [int]$Rate = 2
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Speech

$phrases = Join-Path $PSScriptRoot "voice_phrases.txt"
$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
$installed = $synth.GetInstalledVoices() | Where-Object { $_.Enabled } | ForEach-Object { $_.VoiceInfo }

$pick = $null
if ($Voice) { $pick = $installed | Where-Object { $_.Name -eq $Voice } | Select-Object -First 1 }
if (-not $pick) { $pick = $installed | Where-Object { $_.Culture.Name -eq "en-GB" } | Select-Object -First 1 }
if (-not $pick) { $pick = $installed | Where-Object { $_.Culture.Name -like "en-*" } | Select-Object -First 1 }
if ($pick) { $synth.SelectVoice($pick.Name) }
$synth.Rate = $Rate

$format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050,
    [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,
    [System.Speech.AudioFormat.AudioChannel]::Mono)

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$count = 0
foreach ($line in Get-Content $phrases) {
    if ($line -match '^\s*(#|$)') { continue }
    $key, $text = $line.Split('|', 2)
    $synth.SetOutputToWaveFile((Join-Path $OutDir "$key.wav"), $format)
    $synth.Speak($text)
    $count++
}
$voiceName = $synth.Voice.Name
$synth.SetOutputToNull()
$synth.Dispose()
Write-Host "Generated $count voice clips in $OutDir (voice: $voiceName)"
