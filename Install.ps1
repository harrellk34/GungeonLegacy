[CmdletBinding()]
param([string]$GameFolder, [string]$ProfileFolder, [switch]$BuildOnly)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
function Clean-Path([string]$p) { if ($p) { return $p.Trim().Trim('"') } return '' }
function Get-Managed([string]$root) {
    if (!$root) { return $null }
    if (Test-Path (Join-Path $root 'Assembly-CSharp.dll')) { return $root }
    foreach ($name in @('EtG_Data','Enter the Gungeon_Data','EnterTheGungeon_Data')) {
        $p = Join-Path $root "$name\Managed"
        if (Test-Path (Join-Path $p 'Assembly-CSharp.dll')) { return $p }
    }
    if (Test-Path -LiteralPath $root -PathType Container) {
        foreach ($d in Get-ChildItem -LiteralPath $root -Directory) {
            $p=Join-Path $d.FullName 'Managed'
            if (Test-Path (Join-Path $p 'Assembly-CSharp.dll')) { return $p }
        }
    }
    return $null
}
Write-Host '=== Gungeon Legacy | Build and install ===' -ForegroundColor Cyan
Write-Host 'Close the game before building. This does not modify vanilla game files.'
$GameFolder=Clean-Path $GameFolder
if (!$GameFolder) {
    $candidates=@()
    if (${env:ProgramFiles(x86)}) { $candidates+= (Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps\common\Enter the Gungeon') }
    try { $steam=(Get-ItemProperty 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction Stop).SteamPath; if($steam){$candidates+=(Join-Path $steam 'steamapps\common\Enter the Gungeon')} } catch {}
    foreach($candidate in $candidates){if(Get-Managed $candidate){$GameFolder=$candidate;break}}
    if ($GameFolder) { Write-Host "Game found: $GameFolder" }
    else { $GameFolder=Clean-Path (Read-Host 'Paste Steam game folder (Browse local files)') }
}
$managed=Get-Managed $GameFolder
if (!$managed) { throw 'Could not find EtG_Data\Managed\Assembly-CSharp.dll. Re-run with the correct game folder.' }
$managed=(Resolve-Path -LiteralPath $managed).Path
$ProfileFolder=Clean-Path $ProfileFolder
if (!$ProfileFolder) {
    Write-Host 'In r2modman: choose your profile, install BepInExPack_EtG, then Settings > Browse profile folder.'
    Write-Host 'For manual BepInEx installation, enter the game folder instead.'
    $ProfileFolder=Clean-Path (Read-Host 'Paste the desired mod profile folder')
}
if (!$ProfileFolder -or !(Test-Path -LiteralPath $ProfileFolder -PathType Container)) { throw 'Profile folder not found.' }
$ProfileFolder=(Resolve-Path -LiteralPath $ProfileFolder).Path
if ((Split-Path $ProfileFolder -Leaf) -ieq 'BepInEx') { $bep=$ProfileFolder } else { $bep=Join-Path $ProfileFolder 'BepInEx' }
$core=Join-Path $bep 'core'
foreach ($name in @('BepInEx.dll','0Harmony.dll')) {
    if (!(Test-Path -LiteralPath (Join-Path $core $name))) { throw "Missing $name in $core. Install the Enter the Gungeon BepInEx pack for this profile and try again." }
}
$csc=$null
foreach ($path in @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe","$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe")) {if(Test-Path -LiteralPath $path){$csc=$path;break}}
if (!$csc) { throw 'Windows .NET Framework C# compiler not found. Enable/install .NET Framework 4.8 or use a compatible Roslyn csc.exe.' }
$outDir=Join-Path $here 'build'; New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$out=Join-Path $outDir 'GungeonLegacy.dll'
$rsp=Join-Path $outDir 'compile.rsp'
$refs=@(Get-ChildItem -LiteralPath $managed -Filter '*.dll' -File | ForEach-Object { $_.FullName })
$refs+=@(Join-Path $core 'BepInEx.dll'; Join-Path $core '0Harmony.dll')
$lines=@('/nologo','/target:library','/nostdlib+','/langversion:5','/optimize+',('/out:"'+$out+'"'))
# Use the public Gunfiguration API only when both references are available.
$plugins = Join-Path $bep 'plugins'
if (Test-Path -LiteralPath $plugins) {
    $gunfig = @(Get-ChildItem -LiteralPath $plugins -Recurse -File -Filter 'Gunfig.dll')
    $mtg = @(Get-ChildItem -LiteralPath $plugins -Recurse -File -Filter 'ModTheGungeonAPI.dll')
    if ($gunfig.Count -eq 1 -and $mtg.Count -eq 1) {
        $refs += @($gunfig[0].FullName, $mtg[0].FullName)
        $lines += '/define:GUNFIG'
        Write-Host 'Including Gunfiguration menu support.'
    }
}
if ($lines -notcontains '/define:GUNFIG') {
    Write-Warning 'Building BepInEx configuration only. For the menu install Gunfig 1.2.0 and its API dependency.'
}
$lines+=@($refs | ForEach-Object { '/reference:"'+$_+'"' })
$sources=@(Get-ChildItem -LiteralPath (Join-Path $here 'src') -Recurse -Filter '*.cs' -File | Sort-Object FullName)
if ($sources.Count -eq 0) { throw 'No C# source files found under src.' }
$lines+=@($sources | ForEach-Object { '"'+$_.FullName+'"' })
$lines | Set-Content -LiteralPath $rsp -Encoding UTF8
if (Test-Path -LiteralPath $out) {Remove-Item -LiteralPath $out -Force}
Write-Host "Compiling against $managed and $core ..."
& $csc /noconfig "@$rsp"
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $out)) {throw 'Compilation failed; no plugin was installed.'}
Write-Host "Build succeeded: $out" -ForegroundColor Green
if (!$BuildOnly) {
    $target=Join-Path $bep 'plugins\GungeonLegacy'
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    $existing=Join-Path $target 'GungeonLegacy.dll'
    $progress=Join-Path $bep 'config\GungeonLegacy.progress.txt'
    if ((Test-Path -LiteralPath $existing) -or (Test-Path -LiteralPath $progress)) {
        $backup=Join-Path $outDir ('backup-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
        New-Item -ItemType Directory -Path $backup -Force | Out-Null
        foreach($file in @($existing,$progress,($progress+'.bak'))) {
            if(Test-Path -LiteralPath $file){Copy-Item -LiteralPath $file -Destination $backup -Force}
        }
        Write-Host "Previous version/progress backup: $backup"
    }
    Copy-Item -LiteralPath $out -Destination $existing -Force
    Write-Host "Installed: $target\GungeonLegacy.dll" -ForegroundColor Green
    Write-Host 'Launch modded in r2modman. Look for the Archivist on the east rug in the Breach. Your save and config are under this profile''s BepInEx\config.'
}
