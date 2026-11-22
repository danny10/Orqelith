# Implemented features and limitations

[Español](FEATURES.es.md)

| Area | Implemented in source | Not claimed |
| --- | --- | --- |
| Identity | Registration, login, Identity, JWT, rotating refresh, logout, sessions, TOTP MFA | Enterprise SSO |
| Authorization | Global/Company Admin/Operator roles, permissions, tenant context, remote session checks, audit | Production security certification |
| Tenant model | Organizations, memberships and context selection | Finished multi-tenant UI |
| Customers | Individual/business customers; create, update, get and paginated POST+JSON listings | Full CRM/ERP |
| Charges | Individual/company charges, balances, payments, installments, financial history, idempotency | Payment gateway |
| Realtime | `entity.changed`, `GetMySessionId()`, session revocation monitor | Durable messaging/outbox |
| Operations | EF migrations, SQL health/readiness, Swagger, logging and xUnit tests | Verified production deployment |
| Email | Identity verification/reset token endpoints, configurable SMTP/Mailpit integration | Verified mail-delivery end-to-end |

REST remains the source of truth. SignalR sends lightweight change notices. Modern filtered listings use **POST+JSON**; individual lookup endpoints use `GET`.

The author previously reported 74 non-SQL and 8 isolated SQL tests and manual tenant/SignalR demonstrations; this export does not claim they were rerun.
