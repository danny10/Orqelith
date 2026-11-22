#Requires -Version 5.1
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Push-Location $root
try {
    & dotnet restore .\Orqelith.sln
    if($LASTEXITCODE -ne 0){ throw 'Error al restaurar.' }
    & dotnet build .\Orqelith.sln --no-restore -c Release
    if($LASTEXITCODE -ne 0){ throw 'Error de compilación. Parche no validado.' }
    & dotnet test .\Orqelith.sln --no-build -c Release --filter 'Category!=SqlServer'
    if($LASTEXITCODE -ne 0){ throw 'Error en pruebas no SQL.' }
    & dotnet list .\Orqelith.sln package --vulnerable --include-transitive
    if($LASTEXITCODE -ne 0){ throw 'No se pudo comprobar el estado de dependencias.' }
    Write-Host 'REVISAR: inspeccione si dotnet list reportó paquetes vulnerables.' -ForegroundColor Yellow
} finally {Pop-Location}
