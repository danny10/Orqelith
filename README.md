> **Current reference (2026-11-29):** [Identity, compatibility and evidence](docs/IDENTITY.md). TRAMAVIREL identity integrated in `17d1982` according to maintainer evidence; prior results for `c2a1702` (PR #23) are historical. Clean installation of this candidate remains unexecuted.

> **Historical E1-R9 / E6 status (2026-11-29):** 12/12 blocks and 40/40 P01–P03 requests passed; 551/551 non-SQL automated tests. See [record and pending items](docs/VALIDACION-E1-R9.md). C# formatting and clean E5 source Gitleaks scan passed; original installation updated, 34/34 migrations and local startup confirmed. Earlier figures are historical. Hosted CI, Git history scan, CodeQL, isolated SQL tests, clean install and production remain pending.

> **Engineering cutoff 2026-11-27:** Phase 3 merged into `main` (`e136197`, PRs #10 and #11). Six hardening fixes locally validated and published on `fase4/endurecimiento-preproduccion` through `62e08ff`; final merge pending at the time of this record. [Phase 4 hardening record](docs/ENDURECIMIENTO-FASE4.md). Earlier counts are historical.

> **Cutoff: 2026-11-27, Phase 3 merged into `main` via PR #10 (`400adab`).** 368 cumulative tests and 49 focused regressions passed; 30/30 original migrations. Executed CI checks passed; SQL/CodeQL skipped. Documentation static review; fresh installation and new collection not yet run. [Evidence](docs/TESTING.md).

> **Current security update:** [Security and acceptance guide](docs/SECURITY-HARDENING.md). Includes general rate limiting, CSP, 30-minute recovery, 24-hour email confirmation, MFA data protection, Gitleaks, CodeQL and CI evidence. Conflicting historical instructions are superseded.

# Tramavirel — Multi-tenant Business Platform

![TRAMAVIREL — Enterprise Platform](docs/assets/tramavirel-logo.png)

[License](LICENSE) · [Security policy](SECURITY.md) · [Contributing](CONTRIBUTING.md)

> **Current update:** [Organization administration](docs/ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Español](README.es.md) · **English**

> Independent work in progress. This repository showcases a functional backend and its engineering decisions; it is **not** represented as a deployed, production-ready SaaS product.

Tramavirel is a business platform for freelancers and businesses, covering identities, tenant organizations, individual and corporate customers, charges, partial and full payments, and outstanding balances. Planned additions include inventory, sales, invoicing, reporting, accounting, human resources, payroll and additional commercial UI modules. The Angular administration phase is implemented and locally accepted.

## Stack and services

The table uses **fresh installation** database names. Historical `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb` are not renamed or migrated automatically. Internal identifiers are retained.

| Project | Responsibility | Database |
|---|---|---|
| `OrqelithAuth` | Identity, roles, MFA, sessions, tenant organizations and memberships | `TramavirelAuthDb` |
| `OrqelithClientes` | Individual and business customers, tenant-scoped | `TramavirelClientesDb` |
| `OrqelithCobros` | Charges, payments, installments, balances, ledger and idempotency | `TramavirelCobrosDb` |
| `OrqelithCommon` | Shared JWT/security, exception handling and utilities | None |

**Stack:** .NET 10 · ASP.NET Core · EF Core 10 · SQL Server · Identity · JWT/refresh rotation · TOTP MFA · Serilog · Swagger/OpenAPI · xUnit · Postman. Docker is **optional**, not required for local development.

## Implemented features

- Administrative provisioning, login and mandatory initial password change; public registration denied. Mailpit/SMTP adapter exists, but delivery flows are disabled by default; real delivery pending.
- JWT authentication, rotating refresh tokens, session revocation and global logout.
- MFA verified at login; JWT 15 min, idle 30 min, absolute 8 h; lockout after five failures.
- Tenant organizations, memberships, tenant-scoped data access and audit trail mechanisms.
- Natural-person and business customers (distinct from tenant organizations).
- Transactional charges, installments and settlements, overpayment prevention, balances, history, idempotency.

## Quick start — Windows without Docker

Follow [full setup](docs/SETUP.md): prerequisites, SQL variables and JWT, migrations, first offline Global bootstrap, API startup, MFA, Postman, Angular. The new route automates installation, bootstrap and startup of all three APIs and Angular; clean acceptance is pending. SMTP not required. [Backup and upgrade](docs/BACKUP-RECOVERY.md).

## Test with Postman

Includes 207 requests in 26 folders, an importable secret-free environment and [numbered guide](docs/POSTMAN.md). [Request index](postman/TESTING-GUIDE.md) · [Route matrix](docs/API-ROUTES.md). Isolated SQL validation only; never Run all. P01–P03 passed (40/40); fresh full-collection execution not claimed.

## Documentation ES / EN

[Documentation index](docs/INDEX.md) · [Architecture](docs/ARCHITECTURE.md) · [Setup](docs/SETUP.md) · [Postman](docs/POSTMAN.md) · [Security](docs/SECURITY.md) · [Data model](docs/DATA-MODEL.md) · [API](docs/API.md) · [Testing](docs/TESTING.md) · [Mail](docs/MAIL.md) · [Roadmap](docs/ROADMAP.md) · [Publication checklist](docs/PUBLISH.md) · [Portfolio overview](docs/PORTFOLIO.md)

## Status and transparency

This is an evolving platform; inventory, sales, invoicing and reports are **planned**. Angular administration is implemented and locally accepted. Never commit private connection strings, keys or test users' secrets. `scripts/COMPROBAR_PUBLICACION.ps1` provides preliminary checks, not a security audit or proof of source ownership. No live customer databases are distributed.

## Engineering review

[Audit status](docs/AUDIT-STATUS.md) · [Indexes and isolated SQL tests](docs/DATABASE-VALIDATION.md) · [Real-time roadmap](docs/REALTIME-PLAN.md). The local run included isolated SQL tests and audit verification; it is not production security certification.

## Upgrade: pagination, indexing and SignalR

Personas, Empresas, customer charges, Organizations and Audit now expose paging (`pagina=1`, `tamanoPagina=20`, max 100). Successful creates/updates and payments trigger lightweight SignalR invalidations through `/hubs/tenant` on Clientes/Cobros. JWT, tenant context and permissions are required, and each recipient is revalidated before delivery. Angular includes organization administration; commercial UI modules remain planned. [Pagination and realtime guide](docs/PAGINATION_AND_REALTIME.md).

This release adds EF migrations for sorted tenant indexes, SQL/dependency readiness, HTTPS protection and non-enumerating password recovery SMTP errors. Local .NET compilation and isolated SQL tests passed on November 25; verify the exact publication candidate separately.


## Secure session transport and acceptance
See [hardening and acceptance](docs/HARDENING.md). JSON refresh is Development-only for non-browser clients; Angular uses an HttpOnly cookie.

## Administration frontend and results

Angular 22.3, Angular Material, Signals and Vitest. Login, MFA, organizations, users, roles, permissions, memberships, batch operations, sessions, profile, audit and the shared State selector. From `frontend`, use a Node version compatible with `package.json`, `npm.cmd ci` for a fresh installation and `npm.cmd start`; open `http://localhost:4200`. Start the APIs and configure the local proxy. Do not reinstall dependencies unnecessarily in an already validated copy.


For existing installations, see the [MFA data upgrade](docs/SECURITY-HARDENING.md) and [idempotent refresh recovery](frontend/docs/REFRESH_RELOAD.md).

## Phase 3 status

Module administration, enterprise structure, assignments, personal accounts/space, two-stage approvals and payment reconciliation/outbox are implemented. No outbox publisher or RabbitMQ; commercial screens and personal finance pending. On November 27, 260 non-SQL xUnit and 104 Vitest tests, builds and formatting passed; 450 source hashes matched after validation transfer. Permanent Prettier configuration confirmed. See [features](docs/FEATURES.md), [frontend](docs/FRONTEND.md) and [testing](docs/TESTING.md). PR #10, original-project transfer and local audits completed; see TESTING for remaining evidence and production checks.


[Project structure](docs/PROJECT-STRUCTURE.md) · [Setup](docs/SETUP.md) · [Backup and recovery](docs/BACKUP-RECOVERY.md) · [Postman index](postman/TESTING-GUIDE.md)
