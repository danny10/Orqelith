# Docker Compose — optional local environment

[Español](DOCKER.es.md) · [Reviewer quick start](DEMO-ALIGNERR.md) · [Documentation index](README.md)

Docker is **not required to publish to GitHub or continue using Visual Studio and a local SQL Server instance**. This Compose setup creates a completely **separate SQL Server 2022 container** and its own persistent data volume. It does not read or modify the databases already configured in SSMS on the developer's computer.

## Requirements

- Docker Desktop (Linux containers) or Docker Engine with Compose.
- Enough memory for SQL Server (at least about 2 GB available for SQL plus application memory).
- Free local ports **5101, 5102, 5103 and 14333**. These are bound exclusively to `127.0.0.1`, not publicly exposed.
- Do not run the same local Visual Studio APIs simultaneously on these ports.

## Private configuration

From the repository root, copy `.env.example` to `.env`:

```powershell
Copy-Item .env.example .env
```

Fill in strong, Docker-only `SQL_SA_PASSWORD` and `JWT_KEY` values. The SQL password must meet SQL Server complexity requirements. Avoid `;`, quotation marks and newlines because it is interpolated into connection strings. The JWT signing key must be at least 32 UTF-8 bytes and be the same in all three Docker APIs. Do not reuse SQL credentials or JWT signing keys from existing local services. **Never commit `.env`**. Changing `.env` does not automatically reset the `sa` password in an already initialized persisted SQL volume.

## Easy reviewer start (recommended)

From PowerShell at the repository root:

```powershell
.\scripts\INICIAR_DEMO_DOCKER.ps1
.\scripts\VERIFICAR_DEMO_DOCKER.ps1
```

The first command is an **explicit user action** that runs the steps below: generates a private Docker-only `.env` if needed, brings up an isolated SQL Server, applies existing EF migrations, and starts the APIs. The second checks actual database-backed operations using fictional records. On Linux/macOS run `bash ./scripts/INICIAR_DEMO_DOCKER.sh`. See the [reviewer demo guide](DEMO-ALIGNERR.md). No host databases or existing `.env` are changed.

## First start and explicitly requested migrations

Run from the folder containing `Orqelith.sln`:

```powershell
docker compose up -d sqlserver
docker compose --profile tools run --build --rm migrate
docker compose up -d --build auth clientes cobros
docker compose ps
```

`migrate` applies the checked-in EF Core migrations to **three Docker-only databases** (`OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb`) via the Compose service hostname `sqlserver,1433`. It never generates new migrations, and APIs do not apply them automatically. This command is intentionally manual; review its destination before running it. Failures may occur due to Docker resources, invalid credentials or blocked image/NuGet downloads.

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
