> **Current status (2026-11-25):** [Technical acceptance and production checklist](ACCEPTANCE-2026-11-25.md). 225/225 automated tests passed, none failed or skipped; prior NuGet/npm audits found no vulnerabilities (before the refresh fix). This cutoff supersedes conflicting historical counts and open items.

# Orqelith roadmap — planned evolution

[Español](ROADMAP.es.md) · [Main README](../README.md) · [Technical specification](TECHNICAL-SPECIFICATION.md)

This roadmap describes **planned work**, not shipping commitments or functionality that is already available. Its purpose is to evolve the current backend into a broader business platform with web clients.

| Stage | Status | Scope |
| --- | --- | --- |
| **Backend foundation** | **Implemented in reviewed source** | Auth, users/roles, persons, companies, charges, partial/full payments, balances, history, baseline security, Swagger, Postman and xUnit. |
| **Public repository preparation** | **Local validation passed; repository update pending** | Bilingual README files, technical documentation, database-independent CI, optional Docker setup and secret review. |
| **Commercial operations** | **Planned** | Products/services, suppliers, quotations, sales, purchases and inventory. |
| **Financial administration** | **Planned** | Expenses, payables, receivables, reporting, dashboards and Colombian electronic invoicing with fiscal requirements to be specified. |
| **Organizational scaling** | **Foundation implemented and validated** | Organizations, memberships, granular permissions, audit trails and tenant isolation; branches remain planned. |
| **Interfaces and integrations** | **Partially implemented** | Angular administration accepted; commercial UI, notifications and reminders remain planned. |
| **Optional extensions** | **Ideas to evaluate** | CRM, customer portal, payment gateways, automation and AI. |

## Dependencies for future releases

1. Preserve the current backend; evolve through incremental modules and migrations.
2. **Design company/tenant data isolation and fine-grained permissions before any actual multi-organization deployment.** Tenant isolation and scoped roles are implemented and locally tested; production reconciliation and deployment validation remain required.
3. For sales and inventory, define stock, returns, concurrency and audit rules before linking financial movements.
4. Specify DIAN/legal requirements and integrations before implementing or claiming Colombian electronic-invoicing compliance.
5. Build the Angular frontend against documented API contracts and appropriate authentication/authorization, without exposing backend signing keys or SQL secrets.
6. Add new tests for each implemented rule and keep opt-in SQL tests isolated.

Features listed as planned **must not be presented on GitHub as implemented**. The main README contains a short roadmap; this document expands its organization and dependencies without promising release dates.
