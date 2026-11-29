# Project structure

Tree from commit `400adab`, not a proposed structure. Listed directories exist; some modules keep controllers at their root.

The product identity is Tramavirel; this technical tree remains for compatibility. The three new policy files are at the root.

```text
Orqelith/
├── Orqelith.sln
├── .config/
├── .github/workflows/
├── OrqelithAuth/
│   ├── Core/
│   ├── Data/
│   ├── Migrations/
│   ├── Modules/
│   │   ├── Auditoria/
│   │   ├── Auth/
│   │   ├── Estructura/
│   │   ├── Flujos/
│   │   ├── Modulos/
│   │   ├── Organizaciones/
│   │   ├── Personal/
│   │   ├── Roles/
│   │   ├── Users/
│   ├── Properties/
│   └── Program.cs
├── OrqelithClientes/
│   ├── Core/
│   ├── Migrations/
│   ├── Modules/
│   │   ├── Empresas/
│   │   ├── Personas/
│   ├── Properties/
│   └── Program.cs
├── OrqelithCobros/
│   ├── Core/
│   ├── Integrations/
│   ├── Migrations/
│   ├── Modules/
│   │   ├── Cobros/
│   │   ├── Conciliacion/
│   │   ├── Eventos/
│   │   ├── Pagos/
│   ├── Operations/
│   ├── Properties/
│   └── Program.cs
├── OrqelithCommon/
│   ├── Auditing/
│   ├── Constants/
│   ├── Contracts/
│   ├── Dto/
│   ├── Events/
│   ├── Exceptions/
│   ├── Extensions/
│   ├── Helpers/
│   ├── Middlewares/
│   ├── Operations/
│   ├── Realtime/
│   ├── Security/
├── frontend/
│   ├── public/
│   ├── src/app/
│   │   ├── core/
│   │   │   ├── api/
│   │   │   ├── auth/
│   │   │   ├── config/
│   │   │   ├── guards/
│   │   │   ├── interceptors/
│   │   ├── features/
│   │   │   ├── auth/
│   │   │   ├── branch-assignments/
│   │   │   ├── dashboard/
│   │   │   ├── errors/
│   │   │   ├── modules/
│   │   │   ├── organizations/
│   │   │   ├── personal-accounts/
│   │   │   ├── personal-space/
│   │   │   ├── profile/
│   │   │   ├── sessions/
│   │   │   ├── structure/
│   │   │   ├── workflows/
│   │   ├── layout/
│   │   ├── shared/
│   │   │   ├── directives/
│   │   │   ├── ui/
│   ├── docs/
│   ├── tools/
│   ├── package.json / package-lock.json
│   ├── angular.json / proxy.conf.json
│   └── .husky/
├── tests/
│   ├── OrqelithAuth.Tests/
│   ├── OrqelithClientes.Tests/
│   ├── OrqelithCobros.Tests/
├── docs/
├── postman/
├── scripts/
└── tools/
```

## Responsibilities and conventions

| Path | Responsibility |
|---|---|
| `Program.cs` | DI, configuration, middleware pipeline, authentication/authorization, health and Auth offline bootstrap. |
| `Core/` | Per-service DbContext/design factories and central data model/validation. |
| `Migrations/` | EF migrations and snapshots; apply explicitly to verified target. |
| `Modules/Auth` | Identity, MFA, login, token rotation, sessions and password changes. |
| `Modules/Organizaciones`, `Users`, `Roles`, `Auditoria` | Tenants, memberships, user administration, policies and auditing. |
| `Modules/Modulos`, `Estructura`, `Personal`, `Flujos` | Admission, enterprise units/branches, private accounts/spaces and approvals. |
| `Personas`, `Empresas` | Organization customer records, distinct from tenants. |
| `Cobros`, `Pagos`, `Conciliacion`, `Eventos` | Charges, transactional payments, reconciliation and persisted events. |
| `Integrations/`, `Operations/` | HTTP integrations and charge-service operations. |
| `OrqelithCommon/Security`, `Middlewares`, `Exceptions` | JWT, policy and session checks, limits and consistent errors. |
| `Contracts`, `Dto`, `Events`, `Auditing`, `Realtime` | Shared contracts/DTOs, audit and realtime helpers, no shared DB. |
| `frontend/src/app/core` | Auth state, config, API services, interceptors and guards. |
| `features` | Feature components, standalone Angular, signals, routes and Emerald administration. |
| `shared/ui`, `shared/directives`, `layout` | Reusable controls and shell; HTTP stays in services. |
| `frontend/package-lock.json`, `.husky`, `.prettierrc.json` | Reproducible dependencies, hooks and formatting. |
| `tests`, `frontend/*.json` | xUnit and frontend/Vitest config; frontend specs alongside source. |
| `scripts`, `tools`, `.github/workflows` | Local operations, diagnostics, CI and security; check destinations before writes. |

## Adding a module

1. Define ownership, tenant, policies and DTO contracts before schema changes.
2. Add endpoint, business service, persistence and tests in its owning service; share only contracts with real consumers.
3. Add incremental EF migration if schema changes; review indexes, concurrency and rollback.
4. Add lazy feature route, Angular HTTP service and reuse existing UI; route guards do not replace backend authorization.
5. Update API docs, Postman and negative tests; verify format, CI and dependency/security reviews before PR.

[Architecture](ARCHITECTURE.md) · [Data model](DATA-MODEL.md) · [Frontend](FRONTEND.md) · [Setup](SETUP.md)
