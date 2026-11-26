# Fresh local setup — Windows without Docker

[Español](SETUP.es.md) · [Index](INDEX.md)

## Prerequisites

- Windows 10/11, PowerShell 5.1 or 7, Git, **.NET 10 SDK**, Postman.
- A running **local SQL Server** Developer/Express-compatible instance; Windows authentication and database-creation permission. SSMS is optional.
- WSL 2, Docker, Mailpit and Visual Studio are **not required** to start the three APIs.

> **Safety:** use new, empty project databases. The script refuses existing Orqelith databases unless explicitly overridden. It never edits saved SSMS connections or unrelated project databases.

## Recommended setup (fresh clone)

```powershell
dotnet --version
powershell -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1
```

The setup verifies .NET/SQL, restricts the SQL host to local instances, checks the three project database names are unused, generates one **random private signing key** shared across the services, writes ignored `appsettings.Development.json` files, restores local `dotnet-ef`, and applies the **already committed** migrations. No migrations are generated, and no other database is targeted.

For local SQL Express:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer '.\SQLEXPRESS'
```

Integrated Security is used; no SQL passwords are stored. Do not run this fresh-start workflow on your existing Orqelith databases without explicitly reviewing the consequences.

## Run the three APIs

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
```

This opens three terminals. Alternatively run in separate terminals:

```powershell
dotnet run --project OrqelithAuth --launch-profile http
dotnet run --project OrqelithClientes --launch-profile http
dotnet run --project OrqelithCobros --launch-profile http
```

| Service | Swagger | Health |
|---|---|---|
| Auth | http://localhost:5101/swagger | http://localhost:5101/health |
| Clientes | http://localhost:5102/swagger | http://localhost:5102/health |
| Cobros | http://localhost:5103/swagger | http://localhost:5103/health |

## First global administrator

There are no hard-coded credentials or default admin. In a fresh database:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
```

This invokes offline `--bootstrap-global`, prompts for a new email and a strong password (12+ characters, mixed case, digit, symbol, multiple unique chars). Stop the Auth process first if its binaries are in use. The bootstrap refuses to create a second global admin once one exists.

Start Auth, log in with Postman folder **01**; enroll MFA using folder **02** (`mfa/setup` returns the TOTP setup secret, `mfa/enable` validates a code), then login again and use folder **03** to select a tenant organization.

To demonstrate multi-tenancy in folders 06–08, register two demo users and verify their email using Mailpit/SMTP or a documented development-only offline mechanism; see [Mail](MAIL.md). Use separate credentials for every account.

## Manual setup / SQL authentication

Where integrated authentication is unsuitable, provide private per-service `ConnectionStrings:DefaultConnection` values through ignored `appsettings.Development.json` or `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING`, `COBROS_DB_CONNECTION_STRING`. Set the *same* `Jwt:Key` (at least 32 bytes) in all three APIs, with `Jwt:Issuer=OrqelithAuth`, `Jwt:Audience=OrqelithApis`. For Cobros, set `Services:ClientesBaseUrl=http://localhost:5102/`. Never commit these settings.

Review the target instance, then explicitly apply existing migrations:

```powershell
dotnet tool restore
dotnet ef database update --project OrqelithAuth --startup-project OrqelithAuth --context AuthDbContext
dotnet ef database update --project OrqelithClientes --startup-project OrqelithClientes --context ClientesDbContext
dotnet ef database update --project OrqelithCobros --startup-project OrqelithCobros --context CobrosDbContext
```

Do **not** create a new InitialCreate migration when migrations are already checked in.

## Tests

```powershell
dotnet restore Orqelith.sln
dotnet test Orqelith.sln --filter 'Category!=SqlServer'
```

SQL integration tests need separate, consciously configured test databases: see [Testing](TESTING.md). Then use the [Postman guide](POSTMAN.md).
