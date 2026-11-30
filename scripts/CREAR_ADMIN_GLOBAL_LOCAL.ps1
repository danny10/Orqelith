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
$fresh = Test-TramavirelFreshConfiguration $root
Assert-TramavirelPorts @(5101)
if ($fresh) {
    Assert-TramavirelEnvironment $root
    $service = Get-TramavirelServices | Where-Object { $_.Project -eq 'OrqelithAuth' }
    Get-TramavirelLocalConnection $root $service | Out-Null
}
Write-Host 'TRAMAVIREL offline bootstrap: crea UN Global si no existe.'
$email = Read-Host 'Correo NUEVO del Administrador Global'
if ($email -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') { throw 'Correo invalido.' }
$passwordSecure = Read-Host -AsSecureString 'Contrasena fuerte (oculta)'
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($passwordSecure)
try { $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
$oldEmail = [Environment]::GetEnvironmentVariable('ORQ_BOOTSTRAP_EMAIL','Process')
$oldPass = [Environment]::GetEnvironmentVariable('ORQ_BOOTSTRAP_PASSWORD','Process')
$oldEnv = [Environment]::GetEnvironmentVariable('ASPNETCORE_ENVIRONMENT','Process')
$oldDotnetEnv = $env:DOTNET_ENVIRONMENT
$oldKey = $env:Jwt__Key
$oldConnection = $env:AUTH_DB_CONNECTION_STRING
try {
    if ($fresh) { Set-TramavirelLocalEnvironment $root $service }
    [Environment]::SetEnvironmentVariable('ORQ_BOOTSTRAP_EMAIL',$email,'Process')
    [Environment]::SetEnvironmentVariable('ORQ_BOOTSTRAP_PASSWORD',$password,'Process')
    [Environment]::SetEnvironmentVariable('ASPNETCORE_ENVIRONMENT','Development','Process')
    Push-Location $root
    try {
        if ($fresh) { & dotnet run --project OrqelithAuth --configuration Release --no-restore --no-launch-profile -- --bootstrap-global }
        else { & dotnet run --project OrqelithAuth --no-launch-profile -- --bootstrap-global }
        if ($LASTEXITCODE -ne 0) { throw 'Bootstrap fallido. No intentes crear roles por SQL. Revisa el mensaje del servicio.' }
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
        $env:AUTH_DB_CONNECTION_STRING = $oldConnection
    }
    $password = $null
    $passwordSecure.Dispose()
}
Write-Host 'Listo. Ejecuta INICIAR_LOCAL.ps1 y abre http://localhost:4200. Configura MFA.' -ForegroundColor Green
