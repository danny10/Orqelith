# Orqelith — .NET 10 Multi-tenant Backend

[Español](README.es.md) · **English** · [Documentation index](docs/INDEX.md)

> **Status:** evolving portfolio backend, **not** a deployed or production-certified SaaS. This export excludes known local secrets. Sync any subsequent changes from the author's working copy before pushing to GitHub.

## Purpose and audience

Orqelith is the backend for a future management platform for **freelancers and small-to-medium businesses**. It demonstrates service boundaries, tenant-aware access control and financial consistency across customer management, charges, payments, partial installments and balances.

## Implemented today

- ASP.NET Core Identity, JWT, rotating refresh tokens, TOTP MFA, revocable sessions, roles and permissions.
- Tenant organizations, memberships, tenant-scoped data and audit events.
- Individual and business customers, filtered **POST+JSON** listing with pagination (page size capped at 100).
- Charges, payments, installments, outstanding balances, overpayment checks, transactional updates and idempotency.
- **SignalR** on `/hubs/tenant`: organization-scoped minimal change events, recipient session validation and a background monitor that closes revoked WebSockets; includes a local HTML verification client.
- Swagger/OpenAPI, EF Core migrations, SQL health checks, structured logging, xUnit tests and Postman collections.

**Not yet implemented:** Angular UI, mobile app, inventory, sales, invoicing and reporting. Mail delivery end-to-end verification remains pending. See the [roadmap](docs/ROADMAP.md).

## Solution layout

| Project | Scope | SQL database |
| --- | --- | --- |
| `OrqelithAuth` | Identity, MFA, permissions, sessions, organizations | `OrqelithAuthDb` |
| `OrqelithClientes` | Individual and business customers | `OrqelithClientesDb` |
| `OrqelithCobros` | Charges, payments, installments, ledger, idempotency | `OrqelithCobrosDb` |
| `OrqelithCommon` | Shared security, contracts, SignalR and cross-cutting code | None |
| `tests` | Service tests | SQL tests require explicit isolation |

Microservices are chosen intentionally to showcase **bounded contexts, per-service persistence and HTTP contracts**. A modular monolith would be simpler for a small deployment; this choice trades operational simplicity for explicit domain boundaries. [Architecture and trade-offs](docs/ARCHITECTURE.md).

## Windows quick start (Docker not required)

**Required:** Windows PowerShell 5.1+, .NET 10 SDK, local SQL Server 2022 Developer/Express or compatible (Windows Authentication), permissions to create three new databases, a browser and Postman. Git and Visual Studio are optional. The scripts do not alter existing SSMS saved connections.

1. Clone the repository and open PowerShell in the folder containing `Orqelith.sln`.
2. Confirm that `dotnet --info` works and your local SQL instance is running.
3. Create the three Orqelith databases, private local settings and apply EF migrations:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer "localhost"
   ```

   The script refuses **existing** Orqelith databases and does not overwrite private settings. For a named local instance use `-SqlServer ".\SQLEXPRESS"`.
4. With Auth stopped, create the first global administrator (prompts for private credentials):

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
   ```

5. Launch the three APIs:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
   ```

6. Open Swagger: [Auth](http://localhost:5101/swagger), [Customers](http://localhost:5102/swagger), [Charges](http://localhost:5103/swagger). Import the [84-request Postman collection](postman/Orqelith.postman_collection.json) and [secret-free environment example](postman/Orqelith.postman_environment.example.json), then follow the [reviewer demo](docs/DEMO.md).

**Important:** never re-run first-time setup over your existing databases without reviewing [the detailed setup guide](docs/SETUP.md). Docker configuration is optional and is not claimed to provide a fully automated first-run setup.

## Testing and realtime demo

- **REST:** Postman contains **84 main requests** and a separate **17-scenario POST security regression** collection. [Step-by-step guide](docs/POSTMAN.md).
- **WebSockets:** open `tools/Orqelith_SignalR_Prueba_Visual.html` locally, choose Customers or Charges, paste tenant-context JWT values, then verify events and session revocation using **Consultar sesión**. [SignalR guide](docs/SIGNALR.md).
- **Automated:** `dotnet test Orqelith.sln --filter "Category!=SqlServer"`. SQL integration tests must use an isolated local database. Previous test results reported by the author are not presented as reruns on this export.

## Documentation

[Index](docs/INDEX.md) · [Architecture](docs/ARCHITECTURE.md) · [Current features](docs/FEATURES.md) · [Setup](docs/SETUP.md) · [Postman](docs/POSTMAN.md) · [SignalR](docs/SIGNALR.md) · [Security](docs/SECURITY.md) · [Data model](docs/DATA-MODEL.md) · [API](docs/API.md) · [Testing](docs/TESTING.md) · [Roadmap](docs/ROADMAP.md) · [Reviewer demo](docs/DEMO.md) · [Publish checklist](docs/PUBLISH.md) · [Future Angular UI](docs/FRONTEND.md).

**Do not publish** local development config, `.env`, credentials, real Postman environments, JWTs, SQL databases, or logs. Review the [publishing checklist](docs/PUBLISH.md) and independently validate installation, dependencies and security before claiming production readiness.
<!-- ORQELITH-VALIDATION-20261122 -->
## Verified portfolio build â€” November 22, 2026

On the exported `Orqelith_GitHub` copy, the author confirmed a successful .NET 10 Release build, **81/81 non-SQL automated tests**, **8/8 isolated SQL Server integration tests** (89/89 in total), and a NuGet vulnerability audit that reported no known vulnerable packages in the configured sources. The GitHub Actions **Backend CI** `verify` job succeeded for commit `9a7f5ef`; CI does **not** execute SQL integration tests. These are results for the verified environment and commit, not a production-readiness certification.
