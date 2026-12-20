param([switch]$TestOnly,[string]$InstallRoot)
$ErrorActionPreference = 'Stop'
if (!$TestOnly -and (Get-Process Gwent -ErrorAction SilentlyContinue)) {throw 'Close GWENT before rebuilding.'}
Push-Location (Split-Path $PSScriptRoot)
try {
if (!$TestOnly) {
python -B Rivals/generate.py
if($LASTEXITCODE){throw 'Roster generation failed'}
python -B Rivals/inventory_beta.py
if($LASTEXITCODE){throw 'Beta inventory failed'}
python -B Rivals/tales.py
if($LASTEXITCODE){throw 'Tales catalog failed'}
}
if(!$InstallRoot){$InstallRoot=(Get-Location).Path}
$game=Resolve-Path (Join-Path $InstallRoot 'GWENT-0.9.24.3.432')
$m="$game/Gwent_Data/Managed"; $l="$game/MelonLoader"
$csc='C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$refs=@("/r:$m/Rewired_Core.dll","/r:$m/Assembly-CSharp.dll","/r:$m/Assembly-CSharp-firstpass.dll","/r:$m/UnityEngine.CoreModule.dll","/r:$m/UnityEngine.dll","/r:$l/MelonLoader.dll","/r:$l/0Harmony.dll","/r:$m/Newtonsoft.Json.dll","/r:$m/Code.RedXML.dll","/r:$m/RedLogger.dll","/r:$m/Code.Plugins.Utils.dll","/r:$m/RedTools.dll","/r:$m/UnityEngine.UI.dll","/r:$m/UnityEngine.UIModule.dll","/r:$m/UnityEngine.ImageConversionModule.dll","/r:$m/UnityEngine.TextRenderingModule.dll","/r:$m/UnityEngine.InputModule.dll","/r:$m/DataAccessProvider.dll")
& $csc /noconfig /nostdlib /r:$m/mscorlib.dll /r:$m/System.dll /r:$m/System.Core.dll /nologo /target:library /nowarn:0649 /out:.\Rivals\PracticeRivals.dll @refs .\Rivals\Rivals.cs .\Rivals\League.cs .\Rivals\Season.cs .\Rivals\Repairs.cs .\Rivals\Elite.cs .\Rivals\Tales.cs .\Rivals\Chronicles.cs .\Rivals\Campaign.cs .\Rivals\Progress.cs .\Rivals\Native.cs .\Rivals\TabCheck.cs .\Rivals\Social.cs .\Rivals\Behavior.cs .\Rivals\Arena.cs
if($LASTEXITCODE){throw 'Compilation failed'}
& $csc /nologo /target:exe /nowarn:0649 /out:.\Rivals\Check.exe @refs .\Rivals\Rivals.cs .\Rivals\League.cs .\Rivals\Season.cs .\Rivals\Repairs.cs .\Rivals\Elite.cs .\Rivals\Tales.cs .\Rivals\Chronicles.cs .\Rivals\Campaign.cs .\Rivals\Progress.cs .\Rivals\Native.cs .\Rivals\TabCheck.cs .\Rivals\Social.cs .\Rivals\Behavior.cs .\Rivals\Arena.cs .\Rivals\Check.cs
if($LASTEXITCODE){throw 'Compilation failed'}
& .\Rivals\Check.exe $game
if($LASTEXITCODE){throw 'Rival checks failed'}
if (!$TestOnly) {
    Copy-Item -LiteralPath Rivals/PracticeRivals.dll -Destination "$game/Mods/PracticeRivals.dll"
    if (Test-Path -LiteralPath Rivals/PracticeRivals.pending) { Remove-Item -LiteralPath Rivals/PracticeRivals.pending }
}
} finally { Pop-Location }
