param([Parameter(Mandatory=$true)][string]$InstallRoot)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $InstallRoot).Path
$repo=Split-Path $PSScriptRoot
$version='GWENT-0.9.24.3.432'
$stage=Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$payload=Join-Path $stage 'payload'
$game=Join-Path $stage $version
$stream='Gwent_Data/StreamingAssets'
Push-Location $repo
try {
    New-Item -Type Directory -Path "$game/$stream/AssetBundles","$stage/Rivals","$payload/Mods","$payload/UserData/Rivals","$repo/dist" -Force | Out-Null
    foreach($name in 'data_definitions','AssetBundles/vanityitems.manifest'){
        Copy-Item -LiteralPath "$root/$version/$stream/$name" -Destination "$game/$stream/$name"
    }
    foreach($name in 'handles.py','packages.txt','timing.txt','hybrids.txt','generate.py','inventory_beta.py','tales.py','elite_art.py'){
        Copy-Item -LiteralPath "Rivals/$name" -Destination "$stage/Rivals"
    }
    foreach($name in 'generate','inventory_beta','tales','elite_art'){
        python -B "$stage/Rivals/$name.py"
        if($LASTEXITCODE){throw "Generator failed $name"}
    }
    & "$repo/Rivals/Build.ps1" -TestOnly -InstallRoot $root
    foreach($name in 'roster.json','draft.json','tales.json','select.txt'){
        Copy-Item -LiteralPath "$game/UserData/Rivals/$name" -Destination "$payload/UserData/Rivals"
    }
    Copy-Item -LiteralPath "$game/UserData/Rivals/Elite" -Recurse -Destination "$payload/UserData/Rivals"
    New-Item -Type Directory -Path "$payload/LocalServer/deploy" -Force | Out-Null
    Copy-Item -LiteralPath LocalServer/deploy/solo_history.py,LocalServer/deploy/solo_shop.py -Destination "$payload/LocalServer/deploy"
    Copy-Item -LiteralPath Rivals/PracticeRivals.dll -Destination "$payload/Mods"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($payload,"$stage/payload.zip")
    python -B Installer/package.py $root "$stage/runtime"
    if($LASTEXITCODE){throw 'Dependency packaging failed'}
    [IO.Compression.ZipFile]::CreateFromDirectory("$stage/runtime","$stage/runtime.zip")
    $compiler="$env:windir/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    python -B Installer/art.py $stage
    if($LASTEXITCODE){throw "Setup artwork failed"}
    & $compiler /nologo /r:Microsoft.CSharp.dll "/win32icon:$stage/setup.ico" "/resource:$stage/panel.png,panel" "/resource:$repo/Installer/NOTICE.md,credits" /target:winexe /r:System.IO.Compression.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "/resource:$stage/payload.zip,payload" "/resource:$stage/runtime.zip,runtime" "/out:$stage/Setup.exe" .\Installer\Setup.cs .\Installer\Fresh.cs .\Installer\Wizard.cs
    if($LASTEXITCODE){throw 'Setup build failed'}
    $test=Start-Process "$stage/Setup.exe" -ArgumentList '--self-test' -Wait -PassThru -WindowStyle Hidden
    if($test.ExitCode){throw 'Installer self-test failed'}
    Copy-Item -LiteralPath "$stage/Setup.exe" -Destination "$repo/dist/Setup.exe" -Force
    Copy-Item -LiteralPath "$stage/Setup-Linux.pyz" -Destination "$repo/dist/Setup-Linux.pyz" -Force
    Get-FileHash "$repo/dist/Setup.exe","$repo/dist/Setup-Linux.pyz"
}finally{
    Pop-Location
    if((Split-Path $stage -Parent) -eq ([IO.Path]::GetTempPath()).TrimEnd('\') -and (Split-Path $stage -Leaf) -match '^[0-9a-f-]{36}$'){
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
