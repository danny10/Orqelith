> **Cutoff: 2026-11-27, Phase 3 merged into `main` via PR #10 (`400adab`).** 368 cumulative tests and 49 focused regressions passed; 30/30 original migrations. Executed CI checks passed; SQL/CodeQL skipped. Documentation static review; fresh installation and new collection not yet run. [Evidence](TESTING.md).

# Architecture

## Architectural style and ownership

Tramavirel is a .NET 10 solution containing three ASP.NET Core Web APIs and one shared class library. Services are deployed and persisted independently; each API owns its SQL Server database and EF Core `DbContext`. The shared project contains cross-cutting contracts, middleware and security helpers, **not** a shared database.

```mermaid
flowchart LR
    Client[API client / Angular administration frontend] --> Auth[OrqelithAuth]
    Client --> Customers[OrqelithClientes]
    Client --> Charges[OrqelithCobros]
    Charges -->|HTTP GET person + caller Bearer token| Customers
    Auth --> AuthDb[(OrqelithAuthDb)]
    Customers --> CustomersDb[(OrqelithClientesDb)]
    Charges --> ChargesDb[(OrqelithCobrosDb)]
    Common[OrqelithCommon] -. shared library .-> Auth
    Common -. shared library .-> Customers
    Common -. shared library .-> Charges
```

| Project | Responsibility | Main modules |
| --- | --- | --- |
| `OrqelithAuth` | Administrative provisioning, authentication, MFA, sessions, organizations, memberships and audit | Auth, Users, Roles, Organizaciones, Modulos, Estructura, Personal, Flujos, Auditoria |
| `OrqelithClientes` | Create, read, list and update natural persons and companies | Personas, Empresas |
| `OrqelithCobros` | Create/read/update charges; record payments/installments; balance and history | Cobros, Pagos, Conciliacion, Outbox |
| `OrqelithCommon` | Shared DTO, contracts, JWT configuration, exceptions and trace/error middleware | Security, Dto, Exceptions, Contracts |

Modules generally use `Controllers`, `Dto`, `Entities`, `Mapper`, `Repository`, `Services`; some controllers live directly at module root. Interfaces define service/repository contracts and ASP.NET Core dependency injection wires implementations in each `Program.cs`.

## Important flows

**Authentication:** authorized administrative provisioning creates Identity accounts; public registration is denied. Login validates the password and active status, issues a signed JWT and a random refresh token. Only a SHA-256 hash of the refresh token is persisted. Refresh rotation atomically revokes the old database token and inserts a replacement; concurrent reuse of the same refresh token is rejected.

**Charge creation:** a caller provides an authenticated JWT and a unique UUID in `Idempotency-Key`. Cobros checks idempotency for that caller, asks Clientes for the referenced person through HTTP, verifies the person is active and that the charge type matches natural/legal-person type, and inserts the charge and idempotency record.

**Payment/partial payment:** Cobros checks ownership and current balance. Within a local SQL transaction it inserts an immutable payment movement and conditionally updates the outstanding amount and status. Concurrent balance changes cause rollback instead of an untracked or overpaid movement.

```mermaid
sequenceDiagram
    participant U as Authenticated caller
    participant C as Cobros API
    participant P as Clientes API
    participant DB as Cobros SQL
    U->>C: POST /api/cobros + Bearer + Idempotency-Key
    C->>DB: Look up (user, idempotency key)
    C->>P: GET /api/personas/{id} with caller token
    P-->>C: Person summary
    C->>DB: Save charge + idempotency record
    C-->>U: 201 + charge response
```

## Design boundaries and current limitations

- Service data stores are separate; references such as `Cobro.PersonaId` are logical IDs, not cross-database foreign keys.
- Clientes scopes operations to the validated organization context. Legacy rows without a tenant remain excluded until authorized reconciliation.
- Charges and payments require a validated tenant context even for Global, with ownership scope for Operator and Consulta.
- There is no message broker, event bus, distributed transaction or deployed API gateway in the reviewed code.
- The shared symmetric JWT signing key must be configured consistently across APIs. Service-to-service requests currently forward the inbound Bearer token.
- Sales, inventory, electronic invoicing and full commercial screens remain roadmap items. Angular administration is implemented.

## Phase 3 extensions

Auth owns module configuration, approval workflows (up to two stages), structure and personal accounts. Customers and Charges check admission with the caller JWT, without additional privilege. Charges persists `payment.recorded.v1` in the payment transaction; no publisher or broker exists. Reconciliation is a consistency query, not bank settlement. Each service revalidates authorization; SignalR notices do not replace REST. Personal space is independent from organization context. See [features](FEATURES.md).
