$ErrorActionPreference='Stop'
if(Get-Process -Name OxygenNotIncluded,OniMoono -ErrorAction SilentlyContinue){throw 'Exit the game before restoring'}
$taskManifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'restore-manifest.json') -Raw|ConvertFrom-Json
$taskTarget=[IO.Path]::GetFullPath($taskManifest.installTo).TrimEnd('\','/')
$taskPrefix=$taskTarget+[IO.Path]::DirectorySeparatorChar
foreach($taskEntry in $taskManifest.oldHashes.PSObject.Properties){
    $taskDest=[IO.Path]::GetFullPath((Join-Path $taskTarget $taskEntry.Name))
    if(!$taskDest.StartsWith($taskPrefix,[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid restore target'}
    New-Item -ItemType Directory -Path (Split-Path -Parent $taskDest) -Force|Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot ('original/'+$taskEntry.Name)) -Destination $taskDest -Force
    if((Get-FileHash -LiteralPath $taskDest -Algorithm SHA256).Hash -ne $taskEntry.Value){throw 'Restore hash mismatch'}
}
foreach($taskRelative in $taskManifest.createdFiles){
    $taskDest=[IO.Path]::GetFullPath((Join-Path $taskTarget $taskRelative))
    if(!$taskDest.StartsWith($taskPrefix,[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid cleanup target'}
    if(Test-Path -LiteralPath $taskDest -PathType Leaf){Remove-Item -LiteralPath $taskDest -Force}
}
Write-Output "Restored original mod at $taskTarget"
