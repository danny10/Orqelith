# TRAMAVIREL roadmap

[Español](ROADMAP.es.md) · [Features](../README.md#capabilities)

| Stage | Status | Scope |
|---|---|---|
| Backend foundation | Implemented | Identity, Customers, Charges and Payments |
| Business administration | Implemented | Multi-tenancy, permissions, modules, structure, personal accounts/space and approvals |
| Commercial interfaces | Planned | Customers, Charges and Payments on existing contracts |
| Commercial operations | Planned | Sales, CRM, purchasing, suppliers, inventory and logistics |
| Finance | Planned | Personal finance, payables, expenses, reports and electronic invoicing |
| Accounting | Planned | General ledger, closing and reporting; local requirements to be defined |
| Human resources | Planned | People management and payroll; legal requirements to be defined |
| Future extensions | To be defined | New modules as needed, preserving architecture and isolation |
| Asynchronous integration | Deferred | Outbox publisher, RabbitMQ, retries and delivery observability |

No committed dates. Define isolation, permissions, concurrency, business rules and tests before expanding modules. Invoicing requires documented and verified legal requirements; DIAN compliance is not claimed. Preserve existing contracts and incremental migrations.

## Real-time evolution

Clientes and Cobros APIs already publish isolated SignalR notifications. Future commercial screens must manage reconnects, context/session changes and authorized REST resynchronization while retaining filters. Distributed delivery and multi-replica scaling require design and validation; a persisted Outbox is not an operational publisher.
