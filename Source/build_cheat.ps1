param(
  [string]$Game = 'C:\Users\sererererererererer\Desktop\Baldi''s Basics Plus 0.14.3',
  [string]$Out = '',
  [string]$Src = '',
  [string]$Core = 'C:\Users\sererererererererer\Desktop\Baldi''s Basics Plus\BepInEx\core'
)

$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'BALDI_Data\Managed'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if ([string]::IsNullOrEmpty($Src)) { $Src = $PSScriptRoot }
if ([string]::IsNullOrEmpty($Out)) { $Out = Split-Path $PSScriptRoot -Parent }
if (-not (Test-Path $Out)) { New-Item -ItemType Directory -Path $Out | Out-Null }
$out = Join-Path $Out 'FunCheat.dll'

$refs = @(
  (Join-Path $core 'BepInEx.dll'),
  (Join-Path $core '0Harmony.dll'),
  (Join-Path $managed 'Assembly-CSharp.dll'),
  (Join-Path $managed 'UnityEngine.dll'),
  (Join-Path $managed 'UnityEngine.CoreModule.dll'),
  (Join-Path $managed 'UnityEngine.IMGUIModule.dll'),
  (Join-Path $managed 'UnityEngine.InputLegacyModule.dll'),
  (Join-Path $managed 'UnityEngine.ImageConversionModule.dll'),
  (Join-Path $managed 'UnityEngine.TextRenderingModule.dll'),
  (Join-Path $managed 'UnityEngine.PhysicsModule.dll'),
  (Join-Path $managed 'UnityEngine.AudioModule.dll'),
  (Join-Path $managed 'UnityEngine.AnimationModule.dll'),
  (Join-Path $managed 'UnityEngine.ParticleSystemModule.dll'),
  (Join-Path $managed 'UnityEngine.AIModule.dll'),
  (Join-Path $managed 'UnityEngine.UIModule.dll'),
  (Join-Path $managed 'UnityEngine.UI.dll'),
  (Join-Path $managed 'UnityEngine.JSONSerializeModule.dll'),
  (Join-Path $managed 'UnityEngine.UnityWebRequestModule.dll'),
  (Join-Path $managed 'UnityEngine.UnityWebRequestAudioModule.dll'),
  (Join-Path $managed 'netstandard.dll')
)
foreach ($r in $refs) { if (-not (Test-Path $r)) { throw "Missing reference: $r" } }

$creditsMusic = Join-Path $Src 'CreditsMusic.wav'
$fireAlarm = Join-Path $Src 'FireAlarm.wav'
$creditsBackground = Join-Path $Src 'CreditsBackground.png'
$fireTexture = Join-Path $Src 'FireTexture.png'
foreach ($p in @($creditsMusic, $fireAlarm, $creditsBackground, $fireTexture)) {
  if (-not (Test-Path $p)) { throw "Missing resource: $p" }
}

$files = @(Get-ChildItem -Path $Src -Filter '*.cs' | ForEach-Object { $_.FullName })
if ($files.Count -eq 0) { throw "No C# sources in $Src" }

# WAV-ресурсы сжимаем gzip'ом (без потерь) и распаковываем уже в игре.
$gzDir = Join-Path (Split-Path $out -Parent) 'resources_gz'
if (Test-Path $gzDir) { Remove-Item $gzDir -Recurse -Force }
New-Item -ItemType Directory -Path $gzDir | Out-Null

function Compress-Resource([string]$Path, [string]$Name) {
  $dst = Join-Path $gzDir ($Name + '.gz')
  $in = [System.IO.File]::OpenRead($Path)
  $outStream = [System.IO.File]::Create($dst)
  $gz = New-Object System.IO.Compression.GZipStream($outStream, [System.IO.Compression.CompressionLevel]::Optimal)
  $buf = New-Object byte[] 81920
  while (($n = $in.Read($buf, 0, $buf.Length)) -gt 0) { $gz.Write($buf, 0, $n) }
  $gz.Dispose(); $outStream.Dispose(); $in.Dispose()
  return $dst
}

$creditsMusicGz = Compress-Resource $creditsMusic 'CreditsMusic.wav'
$fireAlarmGz = Compress-Resource $fireAlarm 'FireAlarm.wav'

$argList = @('/nologo', '/target:library', '/platform:anycpu', '/langversion:5',
  '/codepage:65001', '/optimize+', ('/out:' + $out))
foreach ($r in $refs) { $argList += ('/r:' + $r) }
$argList += ('/resource:' + $creditsMusicGz + ',OpenCodeCheats.CreditsMusic.wav')
$argList += ('/resource:' + $fireAlarmGz + ',OpenCodeCheats.FireAlarm.wav')
$argList += ('/resource:' + $creditsBackground + ',OpenCodeCheats.CreditsBackground.png')
$argList += ('/resource:' + $fireTexture + ',OpenCodeCheats.FireTexture.png')
$argList += $files

Write-Output "Compiling against: $Game"
& $csc @argList
if ($LASTEXITCODE -ne 0) { throw "csc failed with code $LASTEXITCODE" }
Get-Item $out | Select-Object FullName, Length, LastWriteTime
