# TRAMAVIREL — Technical overview

[Español](PORTFOLIO.es.md) · [Index](INDEX.md)

TRAMAVIREL is a modular business administration platform with separate identity, customer and financial services. It includes an Angular administrative frontend and three .NET services with independent databases.

## System design

- Identity, MFA, revocable sessions and policy-based authorization.
- Organization context, memberships and resource-level access controls.
- Transactional charges and payments, idempotency and concurrency control.
- Standalone Angular, Signals, Emerald design and list refresh.
- EF Core migrations, structured logging, health checks and automated tests.

[Architecture](ARCHITECTURE.md) · [Features](FEATURES.md) · [Setup](SETUP.md) · [API](API.md) · [Testing](TESTING.md) · [Roadmap](ROADMAP.md)

The project uses AI-assisted development and review tools, with engineering decisions and validation by the maintainer. Usage rights are set out in the [license](../LICENSE).
