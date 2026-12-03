#Requires -Version 5.1
# Legacy entrypoint: never updates an existing database or accepts SQL credentials.
[CmdletBinding()]
param(
    [string]$SqlServer = 'localhost',
    [string]$SqlUser = '',
    [string]$SqlPassword = '',
    [switch]$FreshInstall
)
$ErrorActionPreference = 'Stop'
if ($PSBoundParameters.ContainsKey('SqlUser') -or $PSBoundParameters.ContainsKey('SqlPassword')) {
    throw 'SQL credentials via script arguments are no longer supported. Use Windows authentication; do not pass passwords.'
}
if (-not $FreshInstall) {
    throw 'Legacy setup retired. For a NEW isolated installation use SETUP_WINDOWS.ps1 with a local SQL instance. Existing databases require separate authorization; nothing was changed.'
}
# Deliberate compatibility entrypoint for the approved clean-install path only.
& (Join-Path $PSScriptRoot 'SETUP_WINDOWS.ps1') -SqlServer $SqlServer
