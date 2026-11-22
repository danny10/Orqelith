# Orqelith roadmap

[Español](ROADMAP.es.md)

**Current implemented backend:** Identity/JWT, rotating refresh tokens, TOTP MFA, revocable sessions, organizations/permissions, individual/business customers, charges/payments/partial installments/balances, POST+JSON pagination and tenant-scoped SignalR with session revocation.

**GitHub readiness (ongoing):** final POST listing 401/403/tenant-isolation regression, CORS/TLS/secrets/log review, direct/transitive NuGet advisories, clean clone setup and the complete GitHub package verification. Repository publication is **not** production certification.

**Next:** publish well-documented backend, demonstrate architecture to portfolio reviewers/Alignerr, and continue via small pull requests.

**Angular frontend after GitHub:** responsive Angular SPA (previously Angular 22 considered; pin the then-supported version at implementation), reusable components/services, JWT/refresh + MFA, tenant selection, role and permission-based navigation, customer management, charges/payments/installments/balances/history, protected routes, centralized HTTP/error handling, **POST+JSON** filters/order/pagination, SignalR reconnect and REST refresh. [Frontend plan](FRONTEND.md).

**Later modules, not implemented yet:** products, inventory, purchasing/sales, quotes, invoicing, financial and business reporting, email/notifications, medical scheduling and histories (subject to healthcare data/security regulatory design), hybrid mobile app, Docker/cloud delivery, reliable outbox/events, load testing and improved observability.

The backend can be published and evaluated **before** these roadmap items are built.
