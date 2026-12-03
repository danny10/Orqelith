#Requires -Version 5.1
[CmdletBinding()]
param([string]$Proyecto = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path)
$ErrorActionPreference = 'Stop'
$scriptRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')).TrimEnd('\','/')
$Proyecto = [IO.Path]::GetFullPath($Proyecto).TrimEnd('\','/')
if (-not $Proyecto.Equals($scriptRoot, [StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath (Join-Path $Proyecto 'Orqelith.sln') -PathType Leaf)) {
    throw 'Run this script only from the intended installation. No rotation was performed.'
}
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
if (Test-TramavirelFreshConfiguration $Proyecto) {
    Assert-TramavirelEnvironment $Proyecto
    Assert-TramavirelPorts @(5101,5102,5103)
    Get-TramavirelLocalKey $Proyecto | Out-Null
    if ((Read-Host 'Invalida JWT anteriores. Escriba ROTAR JWT para confirmar') -cne 'ROTAR JWT') { throw 'Cancelado.' }
    $file = Join-Path $Proyecto 'secrets.tramavirel.json'
    $temp = Join-Path $Proyecto ('secrets.tramavirel.' + [Guid]::NewGuid().ToString('N') + '.json')
    $backup = Join-Path $Proyecto ('secrets.tramavirel.' + [Guid]::NewGuid().ToString('N') + '.json')
    try {
        Write-TramavirelNewJson $temp ([PSCustomObject]@{ProtectedJwtKey=(New-TramavirelProtectedKey)})
        [IO.File]::Replace($temp,$file,$backup)
    } finally { if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp } }
    Write-Host 'Clave de firma local renovada. Respaldo cifrado local guardado. Los access tokens firmados con la clave anterior dejan de ser validos; esto no revoca por si solo los refresh tokens existentes. No inicie las APIs con migraciones pendientes.'
    return
}
throw 'Rotation refused: this installation uses legacy/shared secret sources. Isolate this copy and agree on a rotation procedure first. No User Secrets, project files or keys were changed.'
