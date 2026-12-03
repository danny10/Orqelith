[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$InputDirectory, [Parameter(Mandatory=$true)][string]$OutputDirectory, [string]$BaselineDirectory)
$ErrorActionPreference = 'Stop'
$reviewArgs = @($InputDirectory, $OutputDirectory)
if ($BaselineDirectory) { $reviewArgs += $BaselineDirectory }
& node.exe (Join-Path $PSScriptRoot 'review.mjs') @reviewArgs
if ($LASTEXITCODE -ne 0) { throw 'OpenAPI contract review failed.' }
