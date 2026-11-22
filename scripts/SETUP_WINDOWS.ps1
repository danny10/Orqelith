#Requires -Version 5.1
<#
  Fresh-clone SQL Server setup. LOCAL Windows Integrated Security only.
  Does not alter saved SSMS connections or databases outside the 3 project names.
  Default is to refuse ANY existing Orqelith project database.
#>
[CmdletBinding()]
param(
    [string]$SqlServer = 'localhost',
    [switch]$AllowExisting
)
$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not (Test-Path -LiteralPath (Join-Path $root 'Orqelith.sln') -PathType Leaf)) {
    throw 'Orqelith.sln no existe. Ejecuta desde el repositorio completo.'
}
if ($SqlServer -notmatch '^((localhost|127\.0\.0\.1|\.|\(local\)|\(localdb\))(\\[A-Za-z0-9_-]+)?)(,[0-9]{1,5})?$') {
    throw 'Solo se permite SQL Server LOCAL: localhost, . o .\SQLEXPRESS. No se conectara a servidores remotos.'
}
& dotnet --version | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Instale .NET 10 SDK antes de continuar.' }
$databaseNames = @('OrqelithAuthDb', 'OrqelithClientesDb', 'OrqelithCobrosDb')
$checkBuilder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$checkBuilder.DataSource = $SqlServer
$checkBuilder.InitialCatalog = 'master'
$checkBuilder.IntegratedSecurity = $true
$checkBuilder.TrustServerCertificate = $true
$checkBuilder.ConnectTimeout = 5
$existing = @()
$connectionCheck = New-Object System.Data.SqlClient.SqlConnection -ArgumentList $checkBuilder.ConnectionString
try {
    $connectionCheck.Open()
    $command = $connectionCheck.CreateCommand()
    $command.CommandText = "SELECT [name] FROM sys.databases WHERE [name] IN ('OrqelithAuthDb','OrqelithClientesDb','OrqelithCobrosDb')"
    $reader = $command.ExecuteReader()
    try { while ($reader.Read()) { $existing += [string]$reader.GetString(0) } }
    finally { $reader.Close() }
}
catch {
    throw "No se pudo conectar a SQL Server local '$SqlServer' con Windows Authentication. Inicia SQL Server y verifica permisos. Detalle: $($_.Exception.Message)"
}
finally { $connectionCheck.Dispose() }
if ($existing.Count -gt 0 -and -not $AllowExisting) {
    throw ('Se encontraron bases EXISTENTES: ' + ($existing -join ', ') + '. No se modifico nada. Para una instalacion nueva usa una instancia vacia. -AllowExisting requiere revision consciente.')
}
if ($existing.Count -gt 0 -and $AllowExisting) {
    Write-Warning ('ATENCION: migraciones en bases YA existentes: ' + ($existing -join ', '))
    if ((Read-Host 'Escriba exactamente APLICAR MIGRACIONES para continuar') -cne 'APLICAR MIGRACIONES') {
        throw 'Cancelado. No se modificaron bases.'
    }
}
$services = @(
    @{ Project='OrqelithAuth'; Database='OrqelithAuthDb'; Context='AuthDbContext'; Env='AUTH_DB_CONNECTION_STRING' },
    @{ Project='OrqelithClientes'; Database='OrqelithClientesDb'; Context='ClientesDbContext'; Env='CLIENTES_DB_CONNECTION_STRING' },
    @{ Project='OrqelithCobros'; Database='OrqelithCobrosDb'; Context='CobrosDbContext'; Env='COBROS_DB_CONNECTION_STRING' }
)
# Never overwrite any local Development configuration.
foreach ($service in $services) {
    $destination = Join-Path $root "$($service.Project)\appsettings.Development.json"
    if (Test-Path -LiteralPath $destination) {
        throw "Config privada ya existe: $destination. Cancelado para no sobrescribir claves ni conexiones locales."
    }
    if (-not (Test-Path (Join-Path $root "$($service.Project)\Migrations"))) {
        throw "Faltan migraciones del proyecto $($service.Project)."
    }
}
$randomBytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($randomBytes) }
finally { $rng.Dispose() }
$jwtKey = [System.Convert]::ToBase64String($randomBytes)
$configFiles = @()
foreach ($service in $services) {
    $cs = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $cs.DataSource = $SqlServer
    $cs.InitialCatalog = $service.Database
    $cs.IntegratedSecurity = $true
    $cs.TrustServerCertificate = $true
    $cs.ConnectTimeout = 15
    $example = Join-Path $root "$($service.Project)\appsettings.Development.example.json"
    $destination = Join-Path $root "$($service.Project)\appsettings.Development.json"
    $obj = if (Test-Path -LiteralPath $example) { Get-Content -LiteralPath $example -Raw | ConvertFrom-Json } else { [PSCustomObject]@{} }
    if ($null -eq $obj.ConnectionStrings) { $obj | Add-Member -NotePropertyName 'ConnectionStrings' -NotePropertyValue ([PSCustomObject]@{}) -Force }
    $obj.ConnectionStrings | Add-Member -NotePropertyName 'DefaultConnection' -NotePropertyValue $cs.ConnectionString -Force
    if ($null -eq $obj.Jwt) { $obj | Add-Member -NotePropertyName 'Jwt' -NotePropertyValue ([PSCustomObject]@{}) -Force }
    $obj.Jwt | Add-Member -NotePropertyName 'Key' -NotePropertyValue $jwtKey -Force
    if ($service.Project -eq 'OrqelithAuth') {
        if ($null -eq $obj.Mail) { $obj | Add-Member -NotePropertyName 'Mail' -NotePropertyValue ([PSCustomObject]@{}) -Force }
        $obj.Mail | Add-Member -NotePropertyName 'Mode' -NotePropertyValue 'Mailpit' -Force
    }
    $json = $obj | ConvertTo-Json -Depth 25
    [System.IO.File]::WriteAllText($destination, $json + [Environment]::NewLine, ([System.Text.UTF8Encoding]::new($false)))
    $configFiles += $destination
}
Write-Host 'Configuracion PRIVADA local creada para las 3 APIs. JWT compartido (no se muestra).' -ForegroundColor Green
Push-Location $root
try {
    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo restaurar dotnet-ef.' }
    foreach ($service in $services) {
        $cs = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
        $cs.DataSource = $SqlServer; $cs.InitialCatalog = $service.Database
        $cs.IntegratedSecurity = $true; $cs.TrustServerCertificate = $true
        $old = [Environment]::GetEnvironmentVariable($service.Env,'Process')
        try {
            [Environment]::SetEnvironmentVariable($service.Env,$cs.ConnectionString,'Process')
            Write-Host ("Aplicando migraciones existentes: " + $service.Database) -ForegroundColor Cyan
            & dotnet ef database update --project $service.Project --startup-project $service.Project --context $service.Context
            if ($LASTEXITCODE -ne 0) { throw "Fallo migracion de $($service.Database). Detenido. Verifica manualmente su estado; no reintentes a ciegas." }
        }
        finally { [Environment]::SetEnvironmentVariable($service.Env,$old,'Process') }
    }
}
finally { Pop-Location }
Write-Host 'SQL y Development configurados. Siguiente: .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1 (API Auth detenida), luego .\scripts\INICIAR_LOCAL.ps1.' -ForegroundColor Green
