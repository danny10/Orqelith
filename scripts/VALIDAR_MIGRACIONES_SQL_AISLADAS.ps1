#Requires -Version 5.1
# Apply all EF migrations to three newly generated, GUID-suffixed databases.
# SAFE DEFAULT: dry run. Does not touch existing Orqelith*Db databases.
# Test DBs are intentionally NOT dropped automatically; inspect them before manual removal.
[CmdletBinding()]
param([string]$SqlServer='localhost', [switch]$Run)
$ErrorActionPreference='Stop'
if ($SqlServer -notmatch '^((localhost|127\.0\.0\.1|\.|\(local\)|\(localdb\))(\\[A-Za-z0-9_-]+)?)(,[0-9]{1,5})?$') { throw 'SQL debe ser local.' }
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$id=[Guid]::NewGuid().ToString('N').Substring(0,12)
$targets=@(
  @{Project='OrqelithAuth';Context='AuthDbContext';Var='TRAMAVIREL_AUTH_DB_CONNECTION_STRING';Db="OrqelithMigAuth_$id"},
  @{Project='OrqelithClientes';Context='ClientesDbContext';Var='TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING';Db="OrqelithMigClientes_$id"},
  @{Project='OrqelithCobros';Context='CobrosDbContext';Var='TRAMAVIREL_COBROS_DB_CONNECTION_STRING';Db="OrqelithMigCobros_$id"}
)
if (-not $Run) {
 Write-Host 'DRY RUN: creates 3 brand-new GUID-suffixed SQL databases, applies current EF migrations, leaves databases available for inspection.'
 Write-Host 'Execution: powershell -ExecutionPolicy Bypass -File .\scripts\VALIDAR_MIGRACIONES_SQL_AISLADAS.ps1 -Run'
 return
}
Push-Location $root
try {
 & dotnet tool restore
 if ($LASTEXITCODE -ne 0) { throw 'No se pudo restaurar dotnet-ef.' }
 foreach($t in $targets) {
   $cs=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
   $cs['Data Source']=$SqlServer; $cs['Initial Catalog']=$t.Db; $cs['Integrated Security']=$true; $cs['TrustServerCertificate']=$true
   $old=[Environment]::GetEnvironmentVariable($t.Var,'Process')
   try {
     [Environment]::SetEnvironmentVariable($t.Var,$cs.ConnectionString,'Process')
     Write-Host ('Validating migrations: '+$t.Project+' -> '+$t.Db)
     & dotnet ef database update --project $t.Project --startup-project $t.Project --context $t.Context
     if ($LASTEXITCODE -ne 0) { throw ('EF migration failed: '+$t.Project+'; test DB '+$t.Db) }
   } finally { [Environment]::SetEnvironmentVariable($t.Var,$old,'Process') }
 }
 Write-Host 'Migraciones aplicadas a bases temporales. Comprueba sus tablas y luego elimina SOLAMENTE esos nombres de prueba.' -ForegroundColor Green
} finally {Pop-Location}
