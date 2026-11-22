param(
    [string]$SqlServer = "localhost",
    [string]$SqlUser = "",
    [string]$SqlPassword = ""
)
$ErrorActionPreference = "Stop"
Set-Location (Resolve-Path (Join-Path $PSScriptRoot ".."))
if ((-not [string]::IsNullOrWhiteSpace($SqlUser)) -and [string]::IsNullOrWhiteSpace($SqlPassword)) {
    throw "Si usa autenticacion SQL, proporcione SqlPassword. No incluya su contrasena en scripts de Git."
}
Write-Host "Restaurando herramientas EF Core 10..."
dotnet tool restore
if ($LASTEXITCODE -ne 0) { throw "Fallo dotnet tool restore." }

$services = @(
    @{ Name = "OrqelithAuth"; Database = "OrqelithAuthDb"; Context = "AuthDbContext"; Env = "AUTH_DB_CONNECTION_STRING" },
    @{ Name = "OrqelithClientes"; Database = "OrqelithClientesDb"; Context = "ClientesDbContext"; Env = "CLIENTES_DB_CONNECTION_STRING" },
    @{ Name = "OrqelithCobros"; Database = "OrqelithCobrosDb"; Context = "CobrosDbContext"; Env = "COBROS_DB_CONNECTION_STRING" }
)
foreach ($service in $services) {
    if ([string]::IsNullOrWhiteSpace($SqlUser)) {
        $connection = "Server=$SqlServer;Database=$($service.Database);Integrated Security=True;TrustServerCertificate=True;"
    } else {
        $connection = "Server=$SqlServer;Database=$($service.Database);User ID=$SqlUser;Password=$SqlPassword;TrustServerCertificate=True;"
    }
    [Environment]::SetEnvironmentVariable($service.Env, $connection, "Process")
    $devFile = Join-Path $service.Name "appsettings.Development.json"
    if (-not (Test-Path $devFile)) {
        Copy-Item (Join-Path $service.Name "appsettings.Development.example.json") $devFile
    }
    $cfg = Get-Content $devFile -Raw | ConvertFrom-Json
    $cfg.ConnectionStrings.DefaultConnection = $connection
    $cfg | ConvertTo-Json -Depth 20 | Set-Content -Path $devFile -Encoding utf8

    $project = Join-Path $service.Name "$($service.Name).csproj"
    $migrations = @(Get-ChildItem (Join-Path $service.Name "Migrations") -Filter "*_*.cs" -ErrorAction SilentlyContinue)
    if ($migrations.Count -eq 0) {
        Write-Host "Generando migracion inicial de $($service.Name)..."
        dotnet ef migrations add InitialCreate --project $project --startup-project $project --context $service.Context --output-dir Migrations
        if ($LASTEXITCODE -ne 0) { throw "No se pudo generar la migracion de $($service.Name)." }
    } else {
        Write-Host "$($service.Name): migraciones existentes encontradas; no se regeneran."
    }
    Write-Host "Aplicando migraciones a $($service.Database)..."
    dotnet ef database update --project $project --startup-project $project --context $service.Context
    if ($LASTEXITCODE -ne 0) { throw "No se pudieron aplicar las migraciones de $($service.Name)." }
}
Write-Host "Bases preparadas. Abra Orqelith.sln y ejecute el perfil de todas las APIs (F5)."
