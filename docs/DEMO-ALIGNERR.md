# Tramavirel technical demo — independent Docker environment

[Español](DEMO-ALIGNERR.es.md) · [Home](../README.md) · [Full Docker guide](DOCKER.md) · [Postman](../postman/README.md)

This demo lets a technical reviewer inspect and exercise the **Auth, Clientes, and Cobros** APIs without access to the author's local SQL Server. It contains fictional demo data only, does not require an externally hosted database, and is **not production deployment guidance**.

## Requirements

- Docker Desktop or Docker Engine with **Docker Compose V2** using Linux containers.
- Preferably an **x86-64 / AMD64** machine supported by the SQL Server 2022 Linux container image. Apple Silicon/ARM may need an x86-64 environment; native ARM operation is not guaranteed.
- Enough resources for SQL and three APIs (allocate **at least 4 GB RAM** to Docker if possible).
- Free ports `5101`, `5102`, `5103`, `14333`. Do not run local Visual Studio APIs on the same ports simultaneously.
- Internet connection to download official Microsoft images and NuGet dependencies on the first build.

**No local .NET SDK, SQL Server, or Visual Studio installation is needed** for Docker mode. Postman is optional.

## Windows quick start: one command

Open PowerShell at the repository root (where `Orqelith.sln` is located), start Docker Desktop in Linux containers mode, then run:

```powershell
.\scripts\INICIAR_DEMO_DOCKER.ps1
```

If your PowerShell execution policy blocks local scripts, use a process-only exception:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_DEMO_DOCKER.ps1
```

The script securely generates a Docker-only `.env` if none exists (it **never overwrites** an existing file), validates Compose, starts an isolated SQL Server container, **explicitly runs checked-in EF Core migrations** for three Docker databases, then builds and starts all three APIs. It does not access host databases or saved SSMS connections. The secret contents are not printed, and `.env` is ignored by Git and excluded from the Docker build context.

## Linux/macOS

```bash
bash ./scripts/INICIAR_DEMO_DOCKER.sh
```

Requires Bash, OpenSSL and curl. To exercise actual SQL-backed API operations on Linux/macOS, run `bash ./scripts/VERIFICAR_DEMO_DOCKER.sh` (requires Python 3); Postman is another option. It creates a restricted `.env` if needed; the migration step runs only because the user explicitly started the demo script.

## Explore APIs

| API | URL |
| --- | --- |
| Auth — registration and token management | http://localhost:5101/swagger |
| Clientes — people and companies | http://localhost:5102/swagger |
| Cobros — charges, payments, and installments | http://localhost:5103/swagger |

The isolated SQL container hosts `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb`, backed by the Docker volume `orqelith_sql_data`. All published ports are restricted to `127.0.0.1`.

## SQL-backed end-to-end check (Windows PowerShell)

```powershell
.\scripts\VERIFICAR_DEMO_DOCKER.ps1
```

This creates **fictional records** through the APIs: a new test user, login and JWT, a customer, a COP 500,000 charge, a COP 200,000 installment, safe idempotent replay, and a COP 300,000 remaining balance check. Passwords and tokens are not printed. Because this script talks to the localhost ports, ensure **the Docker APIs — not local Visual Studio APIs — own those ports**.

Import `postman/Orqelith.postman_collection.json` to exercise all **35 original requests** in order. The collection preserves request methods, URLs, bodies, headers and test scripts. Expected negative responses (401, 403, 409) are part of the exercises. See [Postman guide](../postman/README.md).

## Troubleshooting and cleanup

```powershell
docker compose ps
docker compose logs --tail 100 auth clientes cobros sqlserver
docker compose down
```

`docker compose down` keeps your Docker SQL data. `docker compose down -v` deletes the **Docker SQL volume** permanently; do not do this unless you want to discard that demo data. Neither action touches host SQL Server or SSMS connections. If `.env` changes after SQL has initialized, it does **not** reset the persisted `sa` password.

## Scope and security

- Development-only, loopback-only demonstration; not suitable as a production hosting configuration.
- `sa` is used by this disposable SQL demo; production needs distinct least-privilege database accounts.
- All JWT signing secrets are generated locally and never committed.
- Cobros-to-Clientes HTTP is allowed only under a narrowly opted-in Docker Development configuration; production requires TLS.
- `/health` only checks process availability. The end-to-end script and Postman exercise real database operations.
- Configuration and script checks were **static**. Actual Docker builds, migrations and runtime behavior still need confirmation on a machine with Docker. No external deployment or production readiness is claimed.
