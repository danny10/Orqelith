# Current features and limitations

[Español](FEATURES.es.md) · [Roadmap](ROADMAP.md)

| Area | Implemented | Boundary |
|---|---|---|
| Identity and security | Administrative provisioning, login, Identity, JWT, refresh, MFA, revocation, roles and policies | Public registration disabled; no SSO or production certification |
| Organization | Profiles, memberships, global/company administration, context, suspension and audit | Tenant isolation required |
| Modules | Catalog, authorized capabilities, pause/resume new admissions | Pausing admissions does not block authorized existing operations |
| Structure | Branches, departments, cost centers and user assignments | Assignment grants no business permissions |
| Personal | Individual accounts and independent private space | Personal finance remains planned |
| Approvals | Rules, requests, up to two stages, reassignment, cancellation and linked reissue | No purchases or payments executed; manual cases 110–112 not evidenced |
| Customers | Natural/legal persons, scoped lookup and maintenance | Backend available; commercial UI pending |
| Charges and payments | Charges, balances, full/partial payments, granular permissions, idempotency and reconciliation | Backend available; no gateway or commercial UI |
| Events | SignalR change notices; transactional payment outbox | No outbox publisher or RabbitMQ |
| Frontend | Angular administration and Emerald standard | Not a complete commercial ERP |
| Operations | EF Core, health checks, Serilog, Development Swagger, xUnit, Vitest, configurable SMTP | Real email and production deployment not certified |

The API is the source of truth. See [test evidence](TESTING.md).


## Current references

[Setup](SETUP.md) · [Project structure](PROJECT-STRUCTURE.md) · [Postman](POSTMAN.md) · [HTTP route inventory](API-ROUTES.md) · [Backup and recovery](BACKUP-RECOVERY.md).

Real mail delivery pending; SMTP is not required. The setup and administrative activation guide supersede older instructions. PR #10 merged; new Postman review pending execution.
