param([string]$GameManaged,[string]$InstallTo,[string]$DotNet='dotnet')
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$taskManifest=Get-Content -LiteralPath (Join-Path $taskRoot 'baseline/steam-0.1.7/manifest.json') -Raw | ConvertFrom-Json
$taskBaseline=Join-Path $taskRoot 'baseline/steam-0.1.7/BaiyeEcologyCulture.dll'
if((Get-FileHash -LiteralPath $taskBaseline -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskManifest.dllSha256){throw 'Steam gameplay baseline hash mismatch'}
$taskArgs=@('build',(Join-Path $taskRoot 'EcologyCulture.csproj'),'-c','Release','-v:q','-clp:ErrorsOnly')
if($GameManaged){$taskArgs+="-p:GameManaged=$GameManaged"}
& $DotNet @taskArgs
if($LASTEXITCODE -ne 0){throw 'Presentation build failed'}
& python (Join-Path $taskRoot 'tools/verify-f-assets.py')
if($LASTEXITCODE -ne 0){throw 'Native asset verification failed'}
$taskPackage=Join-Path $taskRoot 'dist/BaiyeEcologyCulture'
New-Item -ItemType Directory -Path $taskPackage -Force | Out-Null
$taskFiles=@('mod.yaml','mod_info.yaml','README.md','CHANGELOG.md')
foreach($taskFile in $taskFiles){Copy-Item -LiteralPath (Join-Path $taskRoot $taskFile) -Destination (Join-Path $taskPackage $taskFile) -Force}
& $DotNet run --project (Join-Path $taskRoot 'tools/CodexCompat') -c Release -- $taskBaseline (Join-Path $taskPackage 'BaiyeEcologyCulture.dll') (Join-Path $taskRoot 'bin/Release/netstandard2.1/BaiyeEcologyCulture.Presentation.dll')
if($LASTEXITCODE -ne 0){throw 'Codex compatibility build failed'}
Copy-Item -LiteralPath (Join-Path $taskRoot 'bin/Release/netstandard2.1/BaiyeEcologyCulture.Presentation.dll') -Destination $taskPackage -Force
$previewSrc = if(Test-Path -LiteralPath (Join-Path $taskRoot 'preview.png')){(Join-Path $taskRoot 'preview.png')}else{(Join-Path $taskRoot 'art/source/baiye_culture_f/ui_0.png')}
Copy-Item -LiteralPath $previewSrc -Destination (Join-Path $taskPackage 'preview.png') -Force
$taskExpected=@($taskFiles)+@('BaiyeEcologyCulture.dll','BaiyeEcologyCulture.Presentation.dll','preview.png')
foreach($taskDir in Get-ChildItem -LiteralPath (Join-Path $taskRoot 'anim/assets') -Directory){
    foreach($taskFile in Get-ChildItem -LiteralPath $taskDir.FullName -File){
        if($taskFile.Extension -notin @('.png','.bytes')){throw "Unexpected asset: $($taskFile.FullName)"}
        $taskRelative='anim/assets/'+$taskDir.Name+'/'+$taskFile.Name
        $taskDestination=Join-Path $taskPackage $taskRelative
        New-Item -ItemType Directory -Path (Split-Path -Parent $taskDestination) -Force | Out-Null
        Copy-Item -LiteralPath $taskFile.FullName -Destination $taskDestination -Force
        $taskExpected+=$taskRelative
    }
}
$taskPrefix=$taskPackage.TrimEnd('\','/')+[IO.Path]::DirectorySeparatorChar
$taskActual=@(Get-ChildItem -LiteralPath $taskPackage -Recurse -File | ForEach-Object {$_.FullName.Substring($taskPrefix.Length).Replace('\','/')})
if(Compare-Object ($taskExpected|Sort-Object) ($taskActual|Sort-Object)){throw 'Package contains missing or unapproved files'}
if($taskActual.Count -ne 37){throw "Expected 37 package files, got $($taskActual.Count)"}
$taskVersion=((Get-Content -LiteralPath (Join-Path $taskPackage 'mod_info.yaml')|Where-Object{$_ -match '^version:'}) -replace '^version:\s*','').Trim()
if($taskVersion -ne '0.1.16'){throw 'Wrong presentation package version'}
$managedForTest=if($GameManaged){$GameManaged}else{'D:\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed'}
& $DotNet run --project (Join-Path $taskRoot 'tests/Bootstrap') -c Release "-p:GameManaged=$managedForTest" -- $taskRoot $managedForTest
if($LASTEXITCODE -ne 0){throw 'Packaged DLL patch validation failed'}
$taskZip=Join-Path $taskRoot "dist/BaiyeEcologyCulture-$taskVersion.zip"
Compress-Archive -LiteralPath $taskPackage -DestinationPath $taskZip -Force
$taskZipHash=(Get-FileHash -LiteralPath $taskZip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath ($taskZip+'.sha256') -Value ($taskZipHash+'  '+(Split-Path -Leaf $taskZip)) -Encoding ascii
if($InstallTo){
    if(Get-Process -Name OxygenNotIncluded,OniMoono -ErrorAction SilentlyContinue){throw 'Exit the game before installation'}
    $taskInstall=[IO.Path]::GetFullPath($InstallTo).TrimEnd('\','/')
    if(!(Test-Path -LiteralPath (Join-Path $taskInstall 'mod.yaml'))){throw 'InstallTo must name the existing Ecology Culture mod directory'}
    if((Get-Content -LiteralPath (Join-Path $taskInstall 'mod.yaml') -Raw) -notmatch 'BaiyeEcologyCulture'){throw 'InstallTo is not Ecology Culture'}
    $taskBackup=Join-Path $taskRoot ('dist/install-backups/Before-'+$taskVersion+'-'+(Get-Date -Format yyyyMMdd-HHmmss))
    New-Item -ItemType Directory -Path $taskBackup -Force | Out-Null
    $taskOld=@{}
    $taskInstallPrefix=$taskInstall+[IO.Path]::DirectorySeparatorChar
    foreach($taskFile in Get-ChildItem -LiteralPath $taskInstall -File -Recurse -Force){
        $taskRelative=$taskFile.FullName.Substring($taskInstallPrefix.Length)
        $taskDestination=Join-Path $taskBackup ('original/'+$taskRelative)
        New-Item -ItemType Directory -Path (Split-Path -Parent $taskDestination) -Force | Out-Null
        Copy-Item -LiteralPath $taskFile.FullName -Destination $taskDestination -Force
        $taskOld[$taskRelative.Replace('\','/')]=(Get-FileHash -LiteralPath $taskFile.FullName -Algorithm SHA256).Hash
        if((Get-FileHash -LiteralPath $taskDestination -Algorithm SHA256).Hash -ne $taskOld[$taskRelative.Replace('\','/')]){throw 'Backup hash mismatch'}
    }
    $taskCreated=@($taskExpected|Where-Object{!$taskOld.ContainsKey($_)})
    [pscustomobject]@{installTo=$taskInstall;version=$taskVersion;createdFiles=$taskCreated;oldHashes=$taskOld}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $taskBackup 'restore-manifest.json') -Encoding utf8
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'restore-install.ps1') -Destination (Join-Path $taskBackup 'Restore.ps1') -Force
    if(Get-Process -Name OxygenNotIncluded,OniMoono -ErrorAction SilentlyContinue){throw 'Game started during backup; installation cancelled'}
    foreach($taskRelative in $taskExpected){
        $taskDestination=Join-Path $taskInstall $taskRelative
        New-Item -ItemType Directory -Path (Split-Path -Parent $taskDestination) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $taskPackage $taskRelative) -Destination $taskDestination -Force
        if((Get-FileHash -LiteralPath $taskDestination -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath (Join-Path $taskPackage $taskRelative) -Algorithm SHA256).Hash){throw "Install hash mismatch: $taskRelative"}
    }
    [pscustomobject]@{installedTo=$taskInstall;backup=$taskBackup;files=$taskExpected.Count;gameplayDllSha256=(Get-FileHash -LiteralPath (Join-Path $taskInstall 'BaiyeEcologyCulture.dll')).Hash;zip=$taskZip}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $taskRoot 'dist/installation-record.json') -Encoding utf8
    Write-Output "Installed $taskInstall; $($taskExpected.Count) files verified; rollback $taskBackup/Restore.ps1"
}
Write-Output "Package $taskZip; $($taskActual.Count) files; SHA256 $taskZipHash"
