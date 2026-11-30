# TRAMAVIREL — Multi-tenant business management platform

![TRAMAVIREL — Enterprise Platform](docs/assets/tramavirel-logo.png)

**English** · [Español](README.es.md) · [License](LICENSE) · [Security](SECURITY.md) · [Contributing](CONTRIBUTING.md)

TRAMAVIREL integrates identity, organization, customer, charge, payment and balance management through a modular architecture, with an administrative frontend and Emerald corporate design.

## Quick start

Follow the [Windows installation guide](docs/SETUP.md) to download the source from GitHub, install prerequisites, create databases, configure the first Global Administrator and launch all three APIs and Angular. Visual Studio, Docker and SMTP are not required.

## Capabilities

- Users, roles, permissions, organizations, memberships, branches, assignments, approvals and personal space.
- JWT, rotating refresh tokens, TOTP MFA, revocable sessions and mandatory initial password change.
- Tenant isolation, individual and business customers, charges, partial and full payments, idempotency, balances and traceability.
- Pagination, concurrency control, administrative auditing and SignalR notifications in commercial APIs.

## Architecture

| Service | Responsibility | Fresh installation database |
|---|---|---|
| Auth | Identity, security and organizations | TramavirelAuthDb |
| Clientes | Individual and business customers | TramavirelClientesDb |
| Cobros | Charges, payments and balances | TramavirelCobrosDb |
| Common | Authorization, JWT and shared utilities | — |

**Technology:** Angular and Angular Material 22.3 · TypeScript · Node.js 26.13.1 · Vitest 4.1.12 · .NET 10 · ASP.NET Core · EF Core · SQL Server 2022 · Identity · Serilog · SignalR · xUnit · Swagger/OpenAPI · Postman.

## Testing and APIs

The [Postman collection](docs/POSTMAN.md) contains 207 requests in 26 folders, a sample environment and scenario instructions. Follow prerequisites and use fictional data and isolated databases. The [request reference](postman/TESTING-GUIDE.md) describes expected results.

See [testing and evidence](docs/TESTING.md) for reproducible automated and functional checks and execution-specific results.

## Documentation

[Setup](docs/SETUP.md) · [Index](docs/INDEX.md) · [Architecture](docs/ARCHITECTURE.md) · [Frontend](docs/FRONTEND.md) · [Data model](docs/DATA-MODEL.md) · [API](docs/API.md) · [Security](docs/SECURITY.md) · [Postman](docs/POSTMAN.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Roadmap](docs/ROADMAP.md)

## Scope

The administrative frontend is implemented. Additional commercial interfaces, inventory, sales, invoicing, accounting and payroll are described in the roadmap. Local installation uses test data; production configuration and real email delivery require separate preparation. Keep secrets, real databases and private configuration outside the repository.
