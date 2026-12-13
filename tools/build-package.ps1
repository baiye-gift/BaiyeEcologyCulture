param([string]$GameManaged,[string]$InstallTo,[string]$DotNet='dotnet')
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'build-presentation-package.ps1') @PSBoundParameters
