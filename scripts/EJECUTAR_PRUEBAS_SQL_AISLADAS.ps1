#Requires -Version 5.1
# Creates and deletes isolated temporary SQL databases, never project DBs.
[CmdletBinding()]
param([string]$SqlServer = 'localhost', [switch]$Run)
$ErrorActionPreference='Stop'
if ($SqlServer -notmatch '^((localhost|127\.0\.0\.1|\.|\(local\)|\(localdb\))(\\[A-Za-z0-9_-]+)?)(,[0-9]{1,5})?$') { throw 'Solo se admite SQL Server local.' }
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $Run) {
    Write-Host 'SOLO INFORMACION: Estas pruebas crean y ELIMINAN bases SQL TEMPORALES generadas con GUID en la instancia LOCAL seleccionada.'
    Write-Host 'No ejecuta ni elimina OrqelithAuthDb, OrqelithClientesDb, OrqelithCobrosDb.'
    Write-Host ('Para ejecutarlas: powershell -ExecutionPolicy Bypass -File .\scripts\EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1 -SqlServer "' + $SqlServer + '" -Run')
    return
}
$connection = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$connection['Data Source'] = $SqlServer
$connection['Initial Catalog'] = 'master'
$connection['Integrated Security'] = $true
$connection['TrustServerCertificate'] = $true
$connection['Connect Timeout'] = 10
$previousOptIn = [Environment]::GetEnvironmentVariable('ORQELITH_ENABLE_SQL_TESTS','Process')
$previousConnection = [Environment]::GetEnvironmentVariable('ORQELITH_TEST_SQL_CONNECTION','Process')
try {
    [Environment]::SetEnvironmentVariable('ORQELITH_ENABLE_SQL_TESTS','1','Process')
    [Environment]::SetEnvironmentVariable('ORQELITH_TEST_SQL_CONNECTION',$connection.ConnectionString,'Process')
    Push-Location $root
    try {
      & dotnet restore .\Orqelith.sln
      if($LASTEXITCODE -ne 0) { throw 'No se pudo restaurar la solución.' }
      foreach($project in @('OrqelithAuth','OrqelithClientes','OrqelithCobros')) {
        Write-Host ('Running isolated SQL integration tests: ' + $project) -ForegroundColor Cyan
        & dotnet test (".\tests\${project}.Tests\${project}.Tests.csproj") --filter 'Category=SqlServer' --no-restore
        if($LASTEXITCODE -ne 0) { throw ('SQL tests failed in ' + $project + '; review output before retry.') }
      }
    } finally { Pop-Location }
}
finally {
    [Environment]::SetEnvironmentVariable('ORQELITH_ENABLE_SQL_TESTS',$previousOptIn,'Process')
    [Environment]::SetEnvironmentVariable('ORQELITH_TEST_SQL_CONNECTION',$previousConnection,'Process')
}
