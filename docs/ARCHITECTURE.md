# Architecture, patterns and trade-offs

[Español](ARCHITECTURE.es.md)

Orqelith is one solution with **three independently hosted ASP.NET Core APIs and a common library**. Each service groups controllers, application services, repositories, entities, DTOs and an EF Core DbContext into domain modules.

```text
Orqelith/
├── OrqelithAuth/       # Identity, MFA, roles, organizations, sessions, audit
├── OrqelithClientes/   # Individual and business customers
├── OrqelithCobros/     # Charges, payments, installments, financial history
├── OrqelithCommon/     # Shared contracts, security, middleware, SignalR
├── tests/              # Service tests
├── postman/            # Main and regression collections, example environment
├── tools/              # Local SignalR HTML tester
├── scripts/            # Install, bootstrap, start and safety reviews
├── docs/               # ES/EN docs
└── Orqelith.sln
```

## Patterns

- **Domain-oriented service boundaries:** Auth, Customers and Charges; no shared SQL database.
- **Controller–Service–Repository and DTOs:** transport concerns, business logic, EF Core persistence and public contracts are separated.
- **Dependency injection / interface abstractions:** `I...Service` and `I...Repository` ease evolution.
- **Remote authorization:** business APIs validate signed JWTs and their session against Auth; organization identity comes from validated claims.
- **Transactions, conditional updates and idempotency:** avoid duplicate charges/payment effects and overpayment.
- **Per-organization SignalR:** `/hubs/tenant`, small best-effort invalidation events and per-connection revocation monitoring.
- **Observability:** Serilog, exception middleware and health endpoints.

## Why microservices rather than a monolith?

The goal is to demonstrate **domain separation, independent persistence, HTTP contracts and security between services**. This does **not** mean the project's current load needs microservices. Compared with a modular monolith, the design introduces extra processes, three databases, network failures, consistency boundaries, observability complexity and deployment overhead. For a small organization, a modular monolith could reasonably be simpler and cheaper.

## Typical flow

Authorized HTTP request → JWT/session/tenant permission → domain service → repository/transaction → commit → small SignalR change event to current tenant members → clients refresh through authorized REST. Revoked sessions are checked before delivery and periodically disconnected.

**Limitations:** SignalR notifications are **best effort**; no outbox, durable event bus, horizontal scale guarantee or completed production deployment is claimed.
