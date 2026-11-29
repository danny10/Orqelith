> **Current reference (2026-11-29):** [Identity, compatibility and baseline evidence](IDENTITY.md). Baseline `c2a1702` (PR #23) has confirmed local Release build and prior CI results (329 non-SQL backend tests and 33 SQL tests); the rebranding still requires validation. Earlier cutoffs are retained as historical evidence.

# Current technical specification — Tramavirel

> **Cutoff: 2026-11-27, Phase 3 merged into `main` via PR #10 (`400adab`).** 368 cumulative tests and 49 focused regressions passed; 30/30 original migrations. Executed CI checks passed; SQL/CodeQL skipped. Documentation static review; fresh installation and new collection not yet run. [Evidence](TESTING.md).

Tramavirel uses three .NET 10 services, EF Core 10.0.15, SQL Server 2022, Common library and Angular/Material 22.3.0 with Vitest 4.1.12. Administration includes organizations, users, MFA, sessions, permissions, structure, modules, personal accounts and approvals. Customers/Charges/Payments backend available; commercial UI planned. Each service validates HS256 JWT, context and policies; separate SQL databases, HTTP with JWT, local transactions and idempotency. Outbox persists events without a publisher. Real mail delivery not operational; administrative activation requires no SMTP. No production certification.

[Architecture](ARCHITECTURE.md) · [Structure](PROJECT-STRUCTURE.md) · [Features](FEATURES.md) · [Data model](DATA-MODEL.md) · [API](API.md) · [All HTTP routes](API-ROUTES.md) · [Security](SECURITY.md) · [Setup](SETUP.md) · [Postman](POSTMAN.md) · [Testing](TESTING.md) · [Roadmap](ROADMAP.md)
