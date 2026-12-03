#Requires -Version 5.1
# Starts the three backend APIs. Validation keeps its dedicated launcher.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if ((Split-Path -Leaf $root) -eq 'Orqelith_Validacion') {
    $validationLauncher = Join-Path $PSScriptRoot 'INICIAR_VALIDACION.ps1'
    if (-not (Test-Path -LiteralPath $validationLauncher -PathType Leaf)) {
        throw 'Missing validation-specific launcher. Do not substitute another installation.'
    }
    & $validationLauncher
    return
}
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
$services = @(Get-TramavirelServices)
$fresh = Test-TramavirelFreshConfiguration $root
Get-Command dotnet -ErrorAction Stop | Out-Null
Assert-TramavirelPorts @(5101,5102,5103)
foreach ($service in $services) {
    if (-not (Test-Path -LiteralPath (Join-Path $root "$($service.Project)\appsettings.Development.json") -PathType Leaf)) {
        throw "Missing private configuration for $($service.Project)."
    }
    Get-TramavirelMigrationIds $root $service | Out-Null
}
if ($fresh) {
    Assert-TramavirelEnvironment $root
    Get-TramavirelLocalKey $root | Out-Null
    foreach ($service in $services) { Assert-TramavirelAppliedMigrations $root $service }
} else {
    Write-Warning 'Existing installation: verify its private database/JWT configuration and applied migrations before starting. No database changes are performed.'
}
$configuration = if ($fresh) { 'Release' } else { 'Debug' }
Build-TramavirelServices -Root $root -Services $services -Configuration $configuration -NoRestore:$fresh
$escapedRoot = $root.Replace("'","''")
$helper = (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1').Replace("'","''")
function Start-TramavirelTerminal([string]$Command) {
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($Command))
    Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','RemoteSigned','-EncodedCommand',$encoded) | Out-Null
}
foreach ($service in $services) {
    $command = "`$ErrorActionPreference='Stop'; `$Host.UI.RawUI.WindowTitle='TRAMAVIREL - $($service.Project)'; Set-Location -LiteralPath '$escapedRoot'; "
    if ($fresh) {
        $command += ". '$helper'; `$service=Get-TramavirelServices | Where-Object { `$_.Project -eq '$($service.Project)' }; Set-TramavirelLocalEnvironment '$escapedRoot' `$service; try { dotnet run --project $($service.Project) --configuration Release --no-build --no-restore --no-launch-profile -- --urls http://localhost:$($service.Port); if (`$LASTEXITCODE -ne 0) { throw 'API startup failed.' } } finally { Remove-Item Env:Jwt__Key,Env:$($service.Env),Env:ASPNETCORE_ENVIRONMENT,Env:DOTNET_ENVIRONMENT -ErrorAction SilentlyContinue }"
    } else {
        $command += "dotnet run --project $($service.Project) --configuration Debug --no-build --no-restore --launch-profile http; if (`$LASTEXITCODE -ne 0) { throw 'API startup failed.' }"
    }
    Start-TramavirelTerminal $command
    Write-Host "Starting $($service.Project). Check the terminal for errors."
}
Write-Host 'Swagger: http://localhost:5101/swagger | :5102/swagger | :5103/swagger'
