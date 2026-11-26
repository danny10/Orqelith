# Technical specification — Orqelith Backend

[Español](TECHNICAL-SPECIFICATION.es.md) · [Documentation index](README.md) · [Docker demo](DEMO-ALIGNERR.md) · [Roadmap](ROADMAP.md)

> **Document status:** this describes the source code prepared for GitHub, not a production-certified deployment. Existing behaviors are grounded in the projects shipped in this repository; future features are listed separately.

## 1. Purpose and current scope

Orqelith is an evolving business operations platform. The current backend implements **authentication, users/roles, people and companies, charges, full and partial payments, balances and movement history**. Sales, inventory, electronic invoicing, web frontend are not implemented yet.

## 2. Technology and services

| Component | Responsibility | Database |
| --- | --- | --- |
| `OrqelithAuth` | Account registration/login, ASP.NET Core Identity, JWT and rotating refresh tokens, users and roles | `OrqelithAuthDb` |
| `OrqelithClientes` | Individual/business customer records | `OrqelithClientesDb` |
| `OrqelithCobros` | Charges, payments, partial settlements, balances, movements and idempotency | `OrqelithCobrosDb` |
| `OrqelithCommon` | Cross-cutting security, DTOs, middleware and contracts | None |

**Stack:** .NET 10, C#, ASP.NET Core Web API, SQL Server 2022, EF Core 10, Identity, JWT, Serilog, Swagger, xUnit, Postman, GitHub Actions and optional Docker Compose. The regular development environment uses local SQL Server; no public server/database is required for GitHub publication.

## 3. Architecture and implemented patterns

The solution combines **service-oriented microservices**, **domain-feature modules**, **dependency injection**, **Service Layer**, **Repository Pattern**, **DTOs**, and **Mappers**. It does not claim to implement every rule of strict Clean Architecture or hexagonal architecture.

```text
Orqelith/
├── Orqelith.sln
├── OrqelithAuth/               # Core, Modules/Auth, Modules/Users, Modules/Roles, Migrations, Program.cs
├── OrqelithClientes/           # Core, Modules/Personas, Modules/Empresas, Migrations, Program.cs
├── OrqelithCobros/             # Core, Integrations, Modules/Cobros, Modules/Pagos, Migrations, Program.cs
├── OrqelithCommon/             # Shared security, contracts and middleware
├── tests/                      # Three xUnit projects
├── docs/                       # Technical guides
├── postman/                    # 35 HTTP example requests
├── scripts/                    # Validation and optional helper scripts
├── .github/workflows/ci.yml
└── docker-compose.yml          # Optional isolated local development environment
```

**Responsibility boundaries:** controllers handle HTTP and endpoint security; services implement use cases and business rules; repositories handle EF Core persistence; entities/DbContexts map SQL data; DTOs/Mappers define API contracts; Common provides cross-cutting helpers. Folder conventions differ slightly by module; not every controller lives under a `Controllers/` directory. See [Architecture](ARCHITECTURE.md), [API](API.md) and [Data model](DATA-MODEL.md).

## 4. Communication, consistency and security

- Each API owns a separate EF Core `DbContext` and SQL Server database. There are no cross-database foreign keys or distributed transactions.
- Cobros calls Clientes through HTTP using `IHttpClientFactory` and forwards a user JWT; it never queries Clientes' database directly.
- Auth uses ASP.NET Core Identity and rotates refresh tokens. All APIs must share consistent JWT issuer, audience and signing-key configuration.
- Charges and payments employ `Idempotency-Key`, access control, balance checks and local SQL transactions where appropriate.
- Migrations are **manual**; the APIs do not apply them at startup.
- Person and company records now enforce per-user ownership from the JWT subject, except a global JWT-validated `Administrador` can access across owners. Organization memberships and tenant-admin boundaries remain a future feature; unowned legacy records are denied by default.

## 5. Local system requirements

- .NET 10 SDK; SQL Server 2022 or a compatible local instance; Visual Studio or CLI; a private local configuration provider. Postman and Docker are optional.
- Keep any unrelated saved SSMS connections unchanged. Use dedicated Orqelith databases and credentials/connection settings.
- Keep `.env`, developer-specific appsettings, passwords, connection strings and tokens out of source control.

## 6. Running with local SQL Server (main path)

1. Open `Orqelith.sln` in Visual Studio or a terminal at the repository root.
2. Ensure the three Orqelith databases exist in your intended SQL Server instance. Do not reapply migrations unnecessarily if they are already up to date.
3. Configure `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING`, `COBROS_DB_CONNECTION_STRING` privately (or each service's private `ConnectionStrings:DefaultConnection`). Provide consistent `Jwt__Issuer`, `Jwt__Audience`, `Jwt__Key` values in all three APIs, and set `Services__ClientesBaseUrl=http://localhost:5102/` for local Cobros development.
4. Restore packages:

   ```powershell
   dotnet restore Orqelith.sln
   ```

5. **Only when provisioning new databases or applying missing migrations**, explicitly inspect the target SQL instance and run:

   ```powershell
   dotnet tool restore
   dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
   dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
   dotnet ef database update --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
   ```

   Design-time `DbContextFactory` classes have local fallbacks: **verify server/database before running migration commands**. See [Data model](DATA-MODEL.md).
6. Start Visual Studio's multi-start solution profile, or run each command in a separate terminal:

   ```powershell
   dotnet run --project ./OrqelithAuth --launch-profile http
   dotnet run --project ./OrqelithClientes --launch-profile http
   dotnet run --project ./OrqelithCobros --launch-profile http
   ```

7. Check Swagger at `http://localhost:5101/swagger`, `http://localhost:5102/swagger`, `http://localhost:5103/swagger`. The `/health` endpoint checks the HTTP process, not SQL connectivity.
8. Import [Postman](../postman/README.md) and run requests 01–35 in sequence with fictional development records. Charge/payment requests **write** to the configured development databases.

## 7. Quality gates and publishing

- Run `./scripts/VERIFICAR_PUBLICACION.ps1` in PowerShell on a .NET 10 machine to restore, build and run non-SQL xUnit tests without database migrations.
- `.github/workflows/ci.yml` runs restore, Release build and non-SQL tests without your personal SQL Server.
- SQL integration tests require explicit opt-in and isolated test databases. See [Testing](TESTING.md).
- Optional [Docker](DOCKER.md) uses a dedicated SQL container instead of the host machine's SQL instance. Actual container execution still needs to be verified on a Docker-capable computer.
- Before the first push, inspect [GitHub publishing](GITHUB.md), tracked files and potential secrets.

## 8. Known limitations

Organization-based tenancy, Angular web frontend, sales, inventory and Colombian electronic invoicing are **not implemented yet**. No production readiness or hosted deployment is claimed. See the [Roadmap](ROADMAP.md) for future work.

## Security, tenancy and architecture

For owner scoping, legacy data migration, revocable sessions, why independent microservices are used over a modular monolith, and failure response strategy see [Isolation](ISOLATION.md), [Architecture decisions](ARCHITECTURE-DECISIONS.md) and [Resilience](RESILIENCE.md). After copying the changes, manually apply the **Auth and Clientes** migrations only to the Orqelith databases. Start Auth first; Clientes and Cobros check sessions against `http://localhost:5101/` by default in Development. Production `Auth__BaseUrl` must use HTTPS.
