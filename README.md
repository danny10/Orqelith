> **Current cutoff: 2026-11-27, local validation.** 260 non-SQL xUnit and 104 Vitest tests passed; final audit, publication and hosted CI remain pending. [Evidence and limitations](docs/TESTING.md).

> **Current security update:** [Security and acceptance guide](docs/SECURITY-HARDENING.md). Includes general rate limiting, CSP, 30-minute recovery, 24-hour email confirmation, MFA data protection, Gitleaks, CodeQL and CI evidence. Conflicting historical instructions are superseded.

# Orqelith — Multi-tenant Business Platform

> **Current update:** [Organization administration](docs/ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Español](README.es.md) · **English**

> Independent work in progress. This repository showcases a functional backend and its engineering decisions; it is **not** represented as a deployed, production-ready SaaS product.

Orqelith is a business platform for freelancers and businesses, covering identities, tenant organizations, individual and corporate customers, charges, partial and full payments, and outstanding balances. Planned additions include inventory, sales, invoicing, reporting and additional commercial UI modules. The Angular administration phase is implemented and locally accepted.

## Stack and services

| Project | Responsibility | Database |
|---|---|---|
| `OrqelithAuth` | Identity, roles, MFA, sessions, tenant organizations and memberships | `OrqelithAuthDb` |
| `OrqelithClientes` | Individual and business customers, tenant-scoped | `OrqelithClientesDb` |
| `OrqelithCobros` | Charges, payments, installments, balances, ledger and idempotency | `OrqelithCobrosDb` |
| `OrqelithCommon` | Shared JWT/security, exception handling and utilities | None |

**Stack:** .NET 10 · ASP.NET Core · EF Core 10 · SQL Server · Identity · JWT/refresh rotation · TOTP MFA · Serilog · Swagger/OpenAPI · xUnit · Postman. Docker is **optional**, not required for local development.

## Implemented features

- Administrative provisioning (public registration denied) and login; Identity email verification and password-reset token flows; configurable **Mailpit (development)** or **real SMTP** delivery. End-to-end mail delivery remains unverified.
- JWT authentication, rotating refresh tokens, session revocation and global logout.
- MFA verified at login; JWT 15 min, idle 30 min, absolute 8 h; lockout after five failures.
- Tenant organizations, memberships, tenant-scoped data access and audit trail mechanisms.
- Natural-person and business customers (distinct from tenant organizations).
- Transactional charges, installments and settlements, overpayment prevention, balances, history, idempotency.

## Quick start — Windows, no Docker

**Requirements:** .NET 10 SDK, a local SQL Server Developer/Express/2022-compatible instance, PowerShell 5.1+, and Postman. Visual Studio is optional.

1. Clone the repository and open PowerShell in its root.
2. Run `powershell -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1`. It accepts **local SQL Server with Windows authentication only**, refuses pre-existing Orqelith databases by default, creates one private shared JWT key and applies each service's existing EF migrations.
3. Run `powershell -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1`, or launch the three APIs in Visual Studio.
4. Open [Auth Swagger](http://localhost:5101/swagger), [Clientes Swagger](http://localhost:5102/swagger), and [Cobros Swagger](http://localhost:5103/swagger).
5. Provision the initial global administrator with `scripts/CREAR_ADMIN_GLOBAL_LOCAL.ps1`, enroll TOTP MFA and follow the [Postman walkthrough](docs/POSTMAN.md). No test admin credentials are embedded in the repository.

For manual setup, SQL-auth configurations, and troubleshooting, see [Setup](docs/SETUP.md).

## Postman demo

The repository includes `postman/Orqelith.postman_collection.json` (**115 requests in folders 00–14**) and a **secret-free** environment sample. The runbook covers login → create organization → select context → customers → charges/payments, followed by negative security and tenant isolation cases. Session revocation and password reset are **disruptive**; read [Postman](docs/POSTMAN.md) first.

Developer-reported manual tests covered folders 06–08 and seven of the nine account-security calls; two email-token confirmation calls remain pending until mail delivery is verified. These reports do not constitute an independently executed test of this archive.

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

Module administration, enterprise structure, assignments, personal accounts/space, two-stage approvals and payment reconciliation/outbox are implemented. No outbox publisher or RabbitMQ; commercial screens and personal finance pending. On November 27, 260 non-SQL xUnit and 104 Vitest tests, builds and formatting passed; 450 source hashes matched after validation transfer. Permanent Prettier configuration confirmed. See [features](docs/FEATURES.md), [frontend](docs/FRONTEND.md) and [testing](docs/TESTING.md). Publication, final audit and original-project transfer remain pending.
