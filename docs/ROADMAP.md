# Orqelith roadmap

[Español](ROADMAP.es.md) · [Features](FEATURES.md)

| Stage | Status | Scope |
|---|---|---|
| Backend foundation | Implemented | Identity, Customers, Charges and Payments |
| Administrative Phase 3 | Development and design accepted locally | Multi-tenancy, permissions, modules, structure, personal accounts/space and approvals |
| Phase 3 closure | In progress | Formatting and validation transfer confirmed; documentation, final audit, backup, original-project transfer, targeted regression, PR and CI pending |
| Commercial interfaces | Planned | Customers, Charges and Payments on existing contracts |
| Commercial operations | Planned | Sales, CRM, purchasing, suppliers, inventory and logistics |
| Finance | Planned | Personal finance, payables, expenses, reports and electronic invoicing |
| Asynchronous integration | Deferred | Outbox publisher, RabbitMQ, retries and delivery observability |

No committed dates. Do not begin another phase until the current one closes. Define isolation, permissions, concurrency, business rules and tests before expanding modules. Invoicing requires documented and verified legal requirements; DIAN compliance is not claimed. Preserve existing contracts and incremental migrations.
