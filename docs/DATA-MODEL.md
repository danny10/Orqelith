# Data model and migrations

[Español](DATA-MODEL.es.md)

Orqelith uses **three independent EF Core DbContexts and databases**, with each service maintaining its own versioned migrations.

| Database | DbContext | Main data area |
| --- | --- | --- |
| `OrqelithAuthDb` | `AuthDbContext` | Identity users/roles, refresh sessions, organizations, memberships, audit events |
| `OrqelithClientesDb` | `ClientesDbContext` | Individual/business customers and tenant/owner scope |
| `OrqelithCobrosDb` | `CobrosDbContext` | Charges, payments/ledger and idempotency, logically linked to the Customers service |

SQL columns generally follow UPPER_SNAKE_CASE conventions where mapped, and entity identifiers are GUIDs. Each service owns its persistence; a logical cross-service link is **not a cross-database foreign key**. Financial updates use transaction and idempotency safeguards.

Apply **existing** migrations only against a dedicated Orqelith SQL instance using [setup instructions](SETUP.md). Do not recreate initial migrations on an already-migrated database or alter unrelated SQL systems.

The authoritative data model is the code in each `Core/*DbContext.cs`, entity definitions and `Migrations/` folders.
