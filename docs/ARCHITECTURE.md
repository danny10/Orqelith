# Architecture

## Architectural style and ownership

TRAMAVIREL is a .NET 10 solution containing three ASP.NET Core Web APIs and one shared class library. Services can run independently and own separate persistent data; each API owns its SQL Server database and EF Core `DbContext`. The shared project contains cross-cutting contracts, middleware and security helpers, **not** a shared database.

```mermaid
flowchart LR
    Client[API client / Angular administration frontend] --> Auth[OrqelithAuth]
    Client --> Customers[OrqelithClientes]
    Client --> Charges[OrqelithCobros]
    Charges -->|HTTP GET person + caller Bearer token| Customers
    Auth --> AuthDb[(TramavirelAuthDb)]
    Customers --> CustomersDb[(TramavirelClientesDb)]
    Charges --> ChargesDb[(TramavirelCobrosDb)]
    Common[OrqelithCommon] -. shared library .-> Auth
    Common -. shared library .-> Customers
    Common -. shared library .-> Charges
```

Database names in the diagram apply to new installations; existing database names and technical identifiers are preserved.

| Project | Responsibility | Main modules |
| --- | --- | --- |
| `OrqelithAuth` | Administrative provisioning, authentication, MFA, sessions, organizations, memberships and audit | Auth, Users, Roles, Organizaciones, Modulos, Estructura, Personal, Flujos, Auditoria |
| `OrqelithClientes` | Create, read, list and update natural persons and companies | Personas, Empresas |
| `OrqelithCobros` | Create/read/update charges; record payments/installments; balance and history | Cobros, Pagos, Conciliacion, Eventos, Idempotencia |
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
    C->>DB: Look up (organization, user, idempotency key)
    C->>P: GET /api/personas/{id}/cobro with caller token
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
- Angular administration is implemented; future functional capabilities and boundaries are recorded in the [roadmap](ROADMAP.md).

## Business administration and events

Auth owns module configuration, approval workflows (up to two stages), structure and personal accounts. Customers and Charges check admission with the caller JWT, without additional privilege. Charges persists `payment.recorded.v1` in the payment transaction; no publisher or broker exists. Reconciliation is a consistency query, not bank settlement. Each service revalidates authorization; SignalR notices do not replace REST. Personal space is independent from organization context. See [features](../README.md#capabilities). The in-memory SignalR registry indexes connections by organization; existing per-delivery remote session validation and monitoring remain mandatory. No authorization cache or unvalidated group fan-out. Outbox remains transaction and reconciliation evidence. Mark an event published only when a defined consumer provides durable acknowledgement; SignalR does not provide that acknowledgement. No broker or deletion of evidence is introduced. By approved decision, an external Outbox publisher is deferred until a consumer is defined; distributed SignalR is deferred until multiple instances per service are needed. The current scope uses one instance per service.

## Architecture decisions

Tramavirel separates identity, customer management, and collection/payment workflows into three bounded contexts and databases, with a small shared contracts project. This provides deliberate decoupling and an opportunity to demonstrate service integration. It does not mean microservices are inherently superior: for a small MVP, a modular monolith is simpler and cheaper to deploy and operate. The decision will be revisited based on real scaling and maintenance evidence.

Auth downtime fails closed: business services cannot authorize users without current session and membership validation. Clientes downtime blocks new Cobro creation because it cannot establish customer ownership. SQL downtime aborts writes rather than leaving unconfirmed partial payments; retries must respect idempotency.

Local development does not simulate high availability. Production planning includes bounded timeouts, metrics, tracing, circuit breakers, cautiously scoped retries, backups/restore exercises, secret rotation and TLS/service identities. These are deployment requirements, not current production claims.

## Resilience and operations

## What the current code does

1. **Clientes outage during charge creation:** `ClientesApiClient` has a 10-second timeout and reports dependency errors. The new charge is not persisted because customer validation comes before saving.
2. **Auth outage during authenticated requests:** Clientes and Cobros reject access after failing live-session validation (HTTP timeout 5 seconds). `/health` reports liveness; `/health/ready` checks dependencies.
3. **SQL Server outage:** dependent requests fail. Local SQL transactions for payments prevent partial balance/payment commits; no distributed transaction coordinator or message broker is currently used.
4. `Idempotency-Key` UUID is required for charges and payments; retries with the same key/payload do not record duplicates.

## Intended production enhancements

- **Infrastructure:** TLS, managed secrets, separate least-privilege DB credentials, tested backup/restore, HA as justified by service objectives.
- **Observability:** metrics, central structured logs, distributed tracing, alerts and distinct readiness versus liveness checks.
- **HTTP resilience:** explicit timeouts, circuit breakers, jittered retries only for safe/idempotent requests, load isolation; never retry financial mutations blindly.
- **Session validation:** scale Auth and SQL as a high-availability dependency, then evaluate secure distributed validation/caching tradeoffs rather than weakening revocation semantics.
- **Events:** introduce outbox/inbox and deduplication before event-driven workflows require messaging.
- **Security:** organization-scoped membership, audit logs, trusted proxy configuration, key rotation and security reviews.

## Why not implement all of that on a local-only backend?

The project currently has no measured production traffic, availability targets, managed infrastructure or operational on-call. Premature gateways, brokers and distributed resiliency frameworks would increase complexity and failure modes without demonstrated benefit. The critical invariants are implemented first: identity, ownership, transactions and idempotency. Local hosting is not a security boundary: production-grade controls are mandatory before exposing live customer data.

## Technical compatibility

Keep `Orqelith.sln`, .NET project paths/names, namespaces, assemblies, Angular/npm configuration, Postman identifiers/files, Docker, workflows, API routes, headers, cookies, storage and MFA keys, JWT, existing databases and migrations. Fresh installations configure `TramavirelAuthDb`, `TramavirelClientesDb` and `TramavirelCobrosDb` without renaming existing databases. Do not perform a global Orqelith-to-Tramavirel replacement. The GitHub name and local folders remain unchanged for compatibility. Branding views use the local PNG.

The three database connection variables are `TRAMAVIREL_AUTH_DB_CONNECTION_STRING`, `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING` and `TRAMAVIREL_COBROS_DB_CONNECTION_STRING`. Other identifiers are preserved; see [private configuration](DEVELOPMENT.md).

The consolidated implementation shares the protected API middleware order and the remote-session transport for HTTP and SignalR. Each service still owns its persistence, health connectivity and business authorization. See [local validation results](TESTING.md#local-validation-results).

## Repository structure

Technical identifiers `Orqelith` are retained. The root contains the solution, configuration, license and policies. Projects own their modules and migrations. Module inventory for the reviewed version:

- `OrqelithAuth/Modules/`: `Asignaciones`, `Auditoria`, `Auth`, `EmailSecurity`, `EspacioPersonal`, `Estructura`, `Flujos`, `Geography`, `GestionUsuarios`, `MFA`, `Membresias`, `Modulos`, `Organizaciones`, `Password`, `Personal`, `Roles`, `Users`.
- `OrqelithClientes/Modules/`: `Empresas`, `Personas`.
- `OrqelithCobros/Modules/`: `Cobros`, `Conciliacion`, `Eventos`, `Idempotencia`, `Pagos`.

### Responsibilities and conventions

| Path | Responsibility |
|---|---|
| `Program.cs` | DI, configuration, middleware pipeline, authentication/authorization, health and dispatch of Auth offline commands (`AuthOfflineCommands`). |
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

### Adding a module

1. Define ownership, tenant, policies and DTO contracts before schema changes.
2. Add endpoint, business service, persistence and tests in its owning service; share only contracts with real consumers.
3. Add incremental EF migration if schema changes; review indexes, concurrency and rollback.
4. Add lazy feature route, Angular HTTP service and reuse existing UI; route guards do not replace backend authorization.
5. Update API docs, Postman and negative tests; verify format, CI and dependency/security reviews before PR.
