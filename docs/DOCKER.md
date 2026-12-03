# Docker Compose — optional local environment

[Español](DOCKER.es.md) · [Usage scenarios](../README.md#capabilities) · [Documentation index](../README.md#documentation)

Docker is **not required to publish to GitHub or continue using Visual Studio and a local SQL Server instance**. This Compose setup creates a completely **separate SQL Server 2022 container** and its own persistent data volume. It does not read or modify the databases already configured in SSMS on the developer's computer.

## Requirements

- Docker Desktop (Linux containers) or Docker Engine with Compose.
- Enough memory for SQL Server (default SQL limit 3 GiB plus 768 MiB per API; allow host overhead).
- Free local ports **5101, 5102, 5103 and 14333**. These are bound exclusively to `127.0.0.1`, not publicly exposed.
- Do not run the same local Visual Studio APIs simultaneously on these ports.

## Private configuration and first start

Docker is optional. Use a new PowerShell terminal at the repository root; environment variables are process-scoped. Never commit secrets. If Auth containers already exist, back up the SQL volume and both Data Protection rings (Identity and MFA) using the previous account **before** moving to the non-root image. Do not recreate an existing Auth container until key recovery is verified. Do not regenerate MFA or change SQL credentials by assumption.

```powershell
$env:SQL_SA_PASSWORD = [System.Net.NetworkCredential]::new('', (Read-Host 'Docker-only SQL password' -AsSecureString)).Password
$env:JWT_KEY = [System.Net.NetworkCredential]::new('', (Read-Host 'Docker-only JWT key (at least 32 bytes)' -AsSecureString)).Password
$env:JWT_ISSUER = 'Tramavirel.Docker'
$env:JWT_AUDIENCE = 'Tramavirel.Docker'
docker compose up -d --wait sqlserver
if ($LASTEXITCODE -ne 0) { throw 'Docker SQL startup failed' }
```

SQL passwords must meet complexity requirements and contain no semicolons, quotes or newlines. Do not reuse Windows credentials. SQL Server 2022 Developer listens on `127.0.0.1:14333`. Verify the mapping (`docker compose port sqlserver 1433`) before applying any migrations. **Explicit approval for all three Docker databases is required before the following commands.** Never target working databases. Use the existing EF tool from the .NET 10 host:

```powershell
$mapping = docker compose port sqlserver 1433
if ($LASTEXITCODE -ne 0 -or $mapping -ne '127.0.0.1:14333') { throw 'Unexpected Docker SQL endpoint' }
dotnet tool restore
if ($LASTEXITCODE -ne 0) { throw 'EF tool restore failed' }
$targets = @(
    @{ Project='OrqelithAuth'; Variable='TRAMAVIREL_AUTH_DB_CONNECTION_STRING'; Context='AuthDbContext'; Database='OrqelithAuthDb' },
    @{ Project='OrqelithClientes'; Variable='TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING'; Context='ClientesDbContext'; Database='OrqelithClientesDb' },
    @{ Project='OrqelithCobros'; Variable='TRAMAVIREL_COBROS_DB_CONNECTION_STRING'; Context='CobrosDbContext'; Database='OrqelithCobrosDb' }
)
foreach ($target in $targets) {
    $previous = [Environment]::GetEnvironmentVariable($target.Variable, 'Process')
    $cs = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $cs['Data Source'] = '127.0.0.1,14333'
    $cs['Initial Catalog'] = $target.Database
    $cs['User ID'] = 'sa'
    $cs['Password'] = $env:SQL_SA_PASSWORD
    $cs['Encrypt'] = $true
    $cs['TrustServerCertificate'] = $true
    try {
        [Environment]::SetEnvironmentVariable($target.Variable, $cs.ConnectionString, 'Process')
        dotnet ef database update --project $target.Project --startup-project $target.Project --context $target.Context
        if ($LASTEXITCODE -ne 0) { throw ('EF failed: ' + $target.Project) }
    } finally { [Environment]::SetEnvironmentVariable($target.Variable, $previous, 'Process') }
}
docker compose up -d --build --wait auth clientes cobros
if ($LASTEXITCODE -ne 0) { throw 'Docker API startup failed' }
docker compose ps
```

No new migrations are generated. All APIs use non-root users, HTTP liveness checks, configurable memory limits and Auth has a dedicated `orqelith_auth_keys` home volume. The original SQL volume is unchanged. Local Linux key storage is private; production requires encrypted storage and certificate protection per [security](SECURITY-HARDENING.md). Verified digest references can be supplied through `DOTNET_SDK_IMAGE`, `DOTNET_RUNTIME_IMAGE` and `SQL_SERVER_IMAGE`; defaults follow the 10.0/2022 maintenance lines, not immutable digests. Close the terminal afterward. Do not print `docker compose config` while credentials are active.

## Check the services

```powershell
Invoke-RestMethod http://localhost:5101/health
Invoke-RestMethod http://localhost:5102/health
Invoke-RestMethod http://localhost:5103/health
```

Swagger: `http://localhost:5101/swagger`, `http://localhost:5102/swagger`, `http://localhost:5103/swagger`. Use only fictional test data with the Postman collection. `/health` confirms that processes respond, **not database readiness**; exercise actual API calls for a database-level check. Troubleshoot with `docker compose logs --tail 100 auth clientes cobros sqlserver`.

## Internal HTTP is limited to development

Cobros calls Clientes at `http://clientes:8080/` only when **all** of the following hold: `ASPNETCORE_ENVIRONMENT=Development`, `Services__AllowDockerHttpInDevelopment=true`, hostname exactly `clientes` and port `8080`. This is a local Docker-only exception. In any production environment use HTTPS with valid certificates and authenticated service-to-service traffic. An isolated Docker network is not equivalent to transport encryption.

## Stop without losing Docker data

```powershell
docker compose down
```

The SQL data remains in the `orqelith_sql_data` named volume. **Do not use `docker compose down -v` if the data must be preserved**. Neither command affects the SQL Server instance installed separately on Windows.

## Existing Windows-hosted SQL Server

Using the SQL instance installed on Windows from inside containers is technically possible, but **this example does not enable it**. That option would require explicit TCP connectivity, a limited SQL login and controlled network rules. It is unnecessary for GitHub and the recommended safe default is the separate Docker SQL instance.

## Verification scope

The configuration and scripts are delivered as source. Their actual build, startup and EF migration behavior must be exercised on a machine with Docker and .NET available; this package does not claim a successful container execution.
