#Requires -Version 5.1
# Opens three independent PowerShell windows for localhost HTTP development profiles.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
foreach ($service in @('OrqelithAuth','OrqelithClientes','OrqelithCobros')) {
    if (-not (Test-Path -LiteralPath (Join-Path $root "$service\appsettings.Development.json"))) {
        throw "Falta configuracion privada para $service. Ejecuta SETUP_WINDOWS.ps1 primero."
    }
}
$escapedRoot = $root.Replace("'","''")
foreach ($service in @('OrqelithAuth','OrqelithClientes','OrqelithCobros')) {
    $command = "Set-Location -LiteralPath '$escapedRoot'; dotnet run --project $service --launch-profile http"
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
    Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-EncodedCommand',$encoded) | Out-Null
    Write-Host "Iniciando $service en su terminal (verifica la ventana por errores)."
}
Write-Host 'Swagger: http://localhost:5101/swagger | :5102/swagger | :5103/swagger'
