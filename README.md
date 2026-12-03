# TRAMAVIREL — Multi-tenant business management platform

![TRAMAVIREL — Enterprise Platform](docs/assets/tramavirel-logo.png)

**English** · [Español](README.es.md) · [License](LICENSE) · [Security](SECURITY.md) · [Contributing](CONTRIBUTING.md)

TRAMAVIREL integrates identity, organization, customer, charge, payment and balance management through a modular architecture, with an administrative frontend and Emerald corporate design.

## Quick start

Follow the [Windows installation guide](docs/SETUP.md) to download the source from GitHub, install prerequisites, create databases, configure the first Global Administrator and launch all three APIs and Angular. Visual Studio, Docker and SMTP are not required.

## Capabilities

| Area | Implemented | Boundary |
|---|---|---|
| Identity and security | Administrative provisioning, login, Identity, JWT, refresh, mandatory initial MFA for Global, revocation, roles and policies | Public registration disabled; no SSO |
| Organization | Profiles, memberships, global/company administration, context, suspension and audit | Tenant isolation required |
| Modules | Catalog, authorized capabilities, pause/resume new admissions | Pausing admissions does not block authorized existing operations |
| Structure | Branches, departments, cost centers and user assignments | Assignment grants no business permissions |
| Personal | Individual accounts and independent private space | Personal finance remains planned |
| Approvals | Rules, requests, up to two stages, reassignment, cancellation and linked reissue | No purchases or payments executed |
| Customers | Natural/legal persons, scoped lookup and maintenance | Backend available; commercial UI pending |
| Charges and payments | Charges, balances, full/partial payments, granular permissions, idempotency and reconciliation | Backend available; no gateway or commercial UI |
| Events | SignalR change notices; transactional payment outbox | No outbox publisher or RabbitMQ |
| Frontend | Angular administration and Emerald standard | Not a complete commercial ERP |
| Operations | EF Core, health checks, Serilog, Development Swagger, xUnit, Vitest, configurable SMTP | Real email requires configuration and verification |

## Architecture

| Service | Responsibility | Fresh installation database |
|---|---|---|
| Auth | Identity, security and organizations | TramavirelAuthDb |
| Clientes | Individual and business customers | TramavirelClientesDb |
| Cobros | Charges, payments and balances | TramavirelCobrosDb |
| Common | Authorization, JWT and shared utilities | — |

**Technology:** Angular and Angular Material 22.3 · TypeScript · Node.js 26.13.1 · Vitest 4.1.12 · .NET 10 · ASP.NET Core · EF Core · SQL Server 2022 · Identity · Serilog · SignalR · xUnit · Swagger/OpenAPI · Postman.

The implementation applies SOLID and separation of responsibilities, REST APIs, DTOs, transactions and concurrency control. Angular uses Signals; administrative views refresh silently.

## Software quality and APIs

December 2 local validation: 972 passed executions in phase 3 (536 non-SQL xUnit, 42 SQL Server, 384 Vitest and 10 Playwright). Subsequently, 29 xUnit/SQL and 7 Vitest targeted regression executions passed for PF-04/AF-01, plus Angular production build. Do not add as unique tests. Postman: 112 manually passed of 115 (3 not applicable); 38 migrations verified; npm and NuGet audits reported no vulnerabilities. See [results and scope](docs/TESTING.md#local-validation-results). GitHub Actions defines the checks; remote execution for this revision and independent review remain pending.

The [Postman collection](docs/POSTMAN.md) contains 115 requests in 22 folders, a 105-variable sample environment and scenario instructions. Use fictional data and isolated databases. See the [request reference](postman/TESTING-GUIDE.md) and [testing guide](docs/TESTING.md).

## Documentation

- Installation and local operation: [Windows](docs/SETUP.md) (includes troubleshooting), [optional Docker](docs/DOCKER.md), [backup and recovery](docs/BACKUP-RECOVERY.md).
- Technical reference: [Architecture and structure](docs/ARCHITECTURE.md), [data model](docs/DATA-MODEL.md), [frontend](docs/FRONTEND.md), [API](docs/API.md), [HTTP route inventory](docs/API-ROUTES.md).
- Security: [authorization and sessions](docs/SECURITY.md), [hardening](docs/SECURITY-HARDENING.md), [tenant isolation](docs/SECURITY-MULTITENANCY.md).
- Development and quality: [development](docs/DEVELOPMENT.md), [testing](docs/TESTING.md), [Postman](docs/POSTMAN.md), [roadmap](docs/ROADMAP.md), [changelog](CHANGELOG.md).

## Scope

The administrative frontend is implemented. Additional commercial interfaces, inventory, sales, invoicing, accounting and payroll are described in the roadmap. Local installation uses test data; production configuration and real email delivery require separate preparation. Keep secrets, real databases and private configuration outside the repository.
