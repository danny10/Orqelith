#Requires -Version 5.1
# Single-use OFFLINE bootstrap for a freshly prepared local Auth database.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not (Test-Path (Join-Path $root 'Orqelith.sln'))) { throw 'Orqelith.sln no encontrado.' }
if (-not (Test-Path (Join-Path $root 'OrqelithAuth\appsettings.Development.json'))) {
    throw 'Configure primero Auth local con SETUP_WINDOWS.ps1 o una configuracion privada equivalente.'
}
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
. (Join-Path $PSScriptRoot 'BOOTSTRAP_INPUT.ps1')
$fresh = Test-TramavirelFreshConfiguration $root
Assert-TramavirelPorts @(5101)
if ($fresh) {
    Assert-TramavirelEnvironment $root
    $service = Get-TramavirelServices | Where-Object { $_.Project -eq 'OrqelithAuth' }
    Get-TramavirelLocalConnection $root $service | Out-Null
}
Write-Host ''
Write-Host 'TRAMAVIREL - Crear Administrador Global' -ForegroundColor Cyan
Write-Host 'Este procedimiento crea una sola cuenta global si todavia no existe.'
do {
    $email = Read-Host 'Correo NUEVO del Administrador Global'
    if ($email -match '^[^@\s]+@[^@\s]+\.[^@\s]+$') { break }
    Write-Host 'Correo invalido. Introduce una direccion completa.' -ForegroundColor Yellow
} while ($true)
$password = Read-TramavirelBootstrapPassword
$oldEmail = [Environment]::GetEnvironmentVariable('ORQ_BOOTSTRAP_EMAIL','Process')
$oldPass = [Environment]::GetEnvironmentVariable('ORQ_BOOTSTRAP_PASSWORD','Process')
$oldEnv = [Environment]::GetEnvironmentVariable('ASPNETCORE_ENVIRONMENT','Process')
$oldDotnetEnv = $env:DOTNET_ENVIRONMENT
$oldKey = $env:Jwt__Key
$oldConnection = $env:TRAMAVIREL_AUTH_DB_CONNECTION_STRING
try {
    if ($fresh) { Set-TramavirelLocalEnvironment $root $service }
    # The child must not inherit legacy bootstrap variables. Send a single ASCII line
    # over stdin (Base64 is transport encoding, not encryption).
    [Environment]::SetEnvironmentVariable('ORQ_BOOTSTRAP_EMAIL',$null,'Process')
    [Environment]::SetEnvironmentVariable('ORQ_BOOTSTRAP_PASSWORD',$null,'Process')
    $privateJson = @{Email=$email;Password=$password} | ConvertTo-Json -Compress
    $privateBytes = [Text.Encoding]::UTF8.GetBytes($privateJson)
    try { $privateInput = [Convert]::ToBase64String($privateBytes) }
    finally { [Array]::Clear($privateBytes,0,$privateBytes.Length) }
    $privateJson = $null
    [Environment]::SetEnvironmentVariable('ASPNETCORE_ENVIRONMENT','Development','Process')
    Push-Location $root
    try {
        if ($fresh) { $privateInput | & dotnet run --project OrqelithAuth --configuration Release --no-restore --no-launch-profile -- --bootstrap-global }
        else { $privateInput | & dotnet run --project OrqelithAuth --no-launch-profile -- --bootstrap-global }
        $bootstrapExitCode = $LASTEXITCODE
        if ($bootstrapExitCode -eq 2) {
            Write-Host 'No se creo el administrador. La validacion del servicio rechazo la contrasena.' -ForegroundColor Yellow
            Write-Host 'Si la validacion local fue correcta, conserva solo el mensaje del error y solicita revision. No compartas la contrasena.'
            exit 2
        }
        if ($bootstrapExitCode -ne 0) { throw 'Bootstrap fallido. No intentes crear roles por SQL. Revisa el mensaje del servicio.' }
    }
    finally { Pop-Location }
}
finally {
    [Environment]::SetEnvironmentVariable('ORQ_BOOTSTRAP_EMAIL',$oldEmail,'Process')
    [Environment]::SetEnvironmentVariable('ORQ_BOOTSTRAP_PASSWORD',$oldPass,'Process')
    [Environment]::SetEnvironmentVariable('ASPNETCORE_ENVIRONMENT',$oldEnv,'Process')
    if ($fresh) {
        $env:DOTNET_ENVIRONMENT = $oldDotnetEnv
        $env:Jwt__Key = $oldKey
        $env:TRAMAVIREL_AUTH_DB_CONNECTION_STRING = $oldConnection
    }
    $password = $null
    $privateJson = $null
    $privateInput = $null
}
Write-Host 'Listo. Ejecuta INICIAR_LOCAL.ps1 y abre http://localhost:4200. Configura MFA.' -ForegroundColor Green
