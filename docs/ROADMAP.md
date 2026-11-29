> **Current reference (2026-11-29):** [Identity, compatibility and baseline evidence](IDENTITY.md). Baseline `c2a1702` (PR #23) has confirmed local Release build and prior CI results (329 non-SQL backend tests and 33 SQL tests); the rebranding still requires validation. Earlier cutoffs are retained as historical evidence.

> **Engineering cutoff 2026-11-27:** Phase 3 merged into `main` (`e136197`, PRs #10 and #11). Six hardening fixes locally validated and published on `fase4/endurecimiento-preproduccion` through `62e08ff`; final merge pending at the time of this record. [Phase 4 hardening record](ENDURECIMIENTO-FASE4.md). Earlier counts are historical.

# Tramavirel roadmap

[Español](ROADMAP.es.md) · [Features](FEATURES.md)

| Stage | Status | Scope |
|---|---|---|
| Backend foundation | Implemented | Identity, Customers, Charges and Payments |
| Administrative Phase 3 | Development and design accepted locally | Multi-tenancy, permissions, modules, structure, personal accounts/space and approvals |
| Phase 3 closure | Merged into main, PRs #10 and #11 | e136197; fresh installation pending |
| Preproduction hardening | Six fixes validated on branch; merge pending | 004, 001, 005, 006, 007, 009; 002 separately |
| Commercial interfaces | Planned | Customers, Charges and Payments on existing contracts |
| Commercial operations | Planned | Sales, CRM, purchasing, suppliers, inventory and logistics |
| Finance | Planned | Personal finance, payables, expenses, reports and electronic invoicing |
| Accounting | Planned | General ledger, closing and reporting; local requirements to be defined |
| Human resources | Planned | People management and payroll; legal requirements to be defined |
| Future extensions | To be defined | New modules as needed, preserving architecture and isolation |
| Asynchronous integration | Deferred | Outbox publisher, RabbitMQ, retries and delivery observability |

No committed dates. Do not begin another phase until the current one closes. Define isolation, permissions, concurrency, business rules and tests before expanding modules. Invoicing requires documented and verified legal requirements; DIAN compliance is not claimed. Preserve existing contracts and incremental migrations.
