# Tramavirel technical portfolio overview

[Español](PORTFOLIO.es.md) · [Index](INDEX.md)

## Purpose

Personal backend for a future business-management platform. The current goal is to demonstrate backend engineering choices, not to suggest a complete deployed SaaS product.

## What a reviewer can inspect

1. **Service boundaries:** Auth, Clientes and Cobros with independent databases and HTTP integration from Cobros to Clientes.
2. **Security:** Identity, JWT, rotating refresh tokens, per-account MFA, revocable sessions and permission policies.
3. **Tenant isolation:** explicitly selected JWT tenant context and scoped data restrictions, with negative Postman tests.
4. **Financial correctness:** transactional payments, overpayment rejection, idempotency and balance calculations.
5. **Engineering hygiene:** EF migrations, structured logging, exception handling, xUnit, Swagger and non-SQL CI.

## Suggested review path

`README.md` → `docs/ARCHITECTURE.md` → fresh setup → three Swagger UIs → Postman folders 00–05 → security scenarios 07–08 → service code → roadmap.

## Transparency

Independently developed work in progress, assisted by AI coding tools with engineering review by the author. An assistant does not turn third-party-owned code into personal code. Missing features and unverified tests are explicitly identified.

The product identity is Tramavirel (formerly Orqelith). AI assistance is used for code, tests, documentation, graphic design and review; describe the actual contributions accurately in professional evaluation. No IP registration or production certification is claimed. [Identity and scope](IDENTITY.md).
