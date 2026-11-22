# Portfolio / Alignerr reviewer demo

[Español](DEMO.es.md)

1. Explain the problem: freelancers and businesses need tenant-scoped customers, charges, partial payments and balances.
2. Show service boundaries (Auth/Customers/Charges/Common), separate databases and microservice trade-offs vs a modular monolith.
3. From the README start three APIs on ports 5101–5103, inspect Swagger and health.
4. Demonstrate Global login/MFA, tenant context A and role/permission checks; explain `sid` and `org_id` claims.
5. Create an individual/company customer, run POST+JSON paginated list; an out-of-tenant ID should return `404`.
6. Create a COP 500,000 charge, add COP 200,000, verify COP 300,000 balance, pay the remainder, show idempotent retry/409 overpayment handling.
7. In the supplied SignalR HTML, connect Admin A, Operator A and tenant B. Send `cobro.changed` only to tenant A, invoke `GetMySessionId()` on Operator, revoke that exact session, verify closure and Admin-only update delivery.
8. Explain constraints and roadmap: production CORS/TLS/secrets/rate-limits, NuGet review, durable outbox, email and future Angular.

Do **not** claim production certification, proven high load scaling, delivered email, shipped Angular or guaranteed Alignerr acceptance.
