#Requires -Version 5.1
# Starts only local TRAMAVIREL development services in separate, named terminals.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1')
$services = @(Get-TramavirelServices)
$fresh = Test-TramavirelFreshConfiguration $root
foreach ($service in $services) {
    if (-not (Test-Path -LiteralPath (Join-Path $root "$($service.Project)\appsettings.Development.json") -PathType Leaf)) {
        throw "Missing private configuration for $($service.Project). Run SETUP_WINDOWS.ps1 for a new installation."
    }
}
if (-not (Test-Path -LiteralPath (Join-Path $root 'frontend\node_modules\@angular\cli\package.json') -PathType Leaf)) { throw 'Frontend dependencies missing. Complete setup first.' }
Get-Command dotnet, npm.cmd -ErrorAction Stop | Out-Null
Assert-TramavirelPorts @(5101,5102,5103,4200)
if ($fresh) {
    Assert-TramavirelEnvironment $root
    foreach ($service in $services) { Get-TramavirelLocalConnection $root $service | Out-Null }
    Get-TramavirelLocalKey $root | Out-Null
} else { Write-Warning 'Existing installation: retaining its configured database/JWT sources. Confirm that they belong to this copy.' }
$configuration = if ($fresh) { 'Release' } else { 'Debug' }
Build-TramavirelServices -Root $root -Services $services -Configuration $configuration -NoRestore:$fresh
Write-Host 'Compilacion de las tres APIs completada. Iniciando aplicaciones...' -ForegroundColor Green
$escapedRoot = $root.Replace("'","''")
$helper = (Join-Path $PSScriptRoot 'LOCAL_CONFIG.ps1').Replace("'","''")
function Start-TramavirelTerminal([string]$Command) {
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($Command))
    Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-EncodedCommand',$encoded) | Out-Null
}
foreach ($service in $services) {
    $command = "`$ErrorActionPreference='Stop'; `$Host.UI.RawUI.WindowTitle='TRAMAVIREL - $($service.Project)'; Set-Location -LiteralPath '$escapedRoot'; "
    if ($fresh) {
        $command += ". '$helper'; `$service=Get-TramavirelServices | Where-Object { `$_.Project -eq '$($service.Project)' }; Set-TramavirelLocalEnvironment '$escapedRoot' `$service; try { dotnet run --project $($service.Project) --configuration Release --no-build --no-restore --no-launch-profile -- --urls http://localhost:$($service.Port) } finally { Remove-Item Env:Jwt__Key,Env:$($service.Env),Env:ASPNETCORE_ENVIRONMENT,Env:DOTNET_ENVIRONMENT -ErrorAction SilentlyContinue }"
    } else { $command += "dotnet run --project $($service.Project) --configuration Debug --no-build --no-restore --launch-profile http" }
    $command += '; if ($LASTEXITCODE -ne 0) { throw "No se pudo iniciar la API. Revisa el error anterior." }'
    Start-TramavirelTerminal $command
}
Start-TramavirelTerminal "`$ErrorActionPreference='Stop'; `$Host.UI.RawUI.WindowTitle='TRAMAVIREL - Angular'; Set-Location -LiteralPath '$escapedRoot\frontend'; npm.cmd start -- --host localhost --port 4200"
Write-Host 'Four terminals started. Wait for successful startup in EACH terminal.' -ForegroundColor Green
Write-Host 'Frontend: http://localhost:4200 | API Swagger: http://localhost:5101/swagger | :5102/swagger | :5103/swagger'
Write-Host 'Stop: Ctrl+C in each of the four TRAMAVIREL terminals, then exit. Do not stop unrelated processes.'
