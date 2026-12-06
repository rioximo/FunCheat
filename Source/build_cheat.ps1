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
$out = Join-Path $Out 'BaldiCheatMenu.dll'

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
  (Join-Path $managed 'UnityEngine.AIModule.dll'),
  (Join-Path $managed 'UnityEngine.UIModule.dll'),
  (Join-Path $managed 'UnityEngine.UI.dll'),
  (Join-Path $managed 'netstandard.dll')
)
foreach ($r in $refs) { if (-not (Test-Path $r)) { throw "Missing reference: $r" } }

$voice = Join-Path $Src 'NullVoice.wav'
if (-not (Test-Path $voice)) { throw "Missing voice resource: $voice" }

$baldiVoice = Join-Path $Src 'BaldiVoice.wav'
if (-not (Test-Path $baldiVoice)) { throw "Missing voice resource: $baldiVoice" }

$music = Join-Path $Src 'NullStyleMusic.wav'
if (-not (Test-Path $music)) { throw "Missing music resource: $music" }

$sprite = Join-Path $Src 'NullSprite.png'
if (-not (Test-Path $sprite)) { throw "Missing sprite resource: $sprite" }

$outro = Join-Path $Src 'OutroVoice.wav'
if (-not (Test-Path $outro)) { throw "Missing outro voice resource: $outro" }

$files = @(Get-ChildItem -Path $Src -Filter '*.cs' | ForEach-Object { $_.FullName })
if ($files.Count -eq 0) { throw "No C# sources in $Src" }

$argList = @('/nologo', '/target:library', '/platform:anycpu', '/langversion:5',
  '/codepage:65001', '/optimize+', ('/out:' + $out))
foreach ($r in $refs) { $argList += ('/r:' + $r) }
$argList += ('/resource:' + $voice + ',OpenCodeCheats.NullVoice.wav')
$argList += ('/resource:' + $baldiVoice + ',OpenCodeCheats.BaldiVoice.wav')
$argList += ('/resource:' + $music + ',OpenCodeCheats.NullStyleMusic.wav')
$argList += ('/resource:' + $sprite + ',OpenCodeCheats.NullSprite.png')
$argList += ('/resource:' + $outro + ',OpenCodeCheats.OutroVoice.wav')
$argList += $files

Write-Output "Compiling against: $Game"
& $csc @argList
if ($LASTEXITCODE -ne 0) { throw "csc failed with code $LASTEXITCODE" }
Get-Item $out | Select-Object FullName, Length, LastWriteTime
