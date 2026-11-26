# Orqelith technical documentation

> **Current update:** [Organization administration](ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Documentación en español](README.es.md) · [Repository overview](../README.md)

These documents describe **implemented code in the reviewed local project snapshot (20 November 2026)**, not a production deployment or a verified GitHub release.

| Document | What it covers |
| --- | --- |
| [Technical specification](TECHNICAL-SPECIFICATION.md) | One-stop overview of patterns, modules, technology and setup |
| [Roadmap](ROADMAP.md) | Planned stages, separated from implemented functionality |
| [Architecture](ARCHITECTURE.md) | Services, responsibilities, dependencies and business flows |
| [API reference](API.md) | Routes, authorization, request fields and response patterns |
| [Data model](DATA-MODEL.md) | Database ownership, entities, relationships and migrations |
| [Security](SECURITY.md) | JWT, authorization, idempotency, privacy and current boundaries |
| [Development](DEVELOPMENT.md) | Local prerequisites, configuration, startup and migration policy |
| [Testing](TESTING.md) | Test projects, execution profiles, isolation and evidence |
| [Reviewer demo](DEMO-ALIGNERR.md) | One-command Docker demo, Swagger, functional check and Postman |
| [Docker](DOCKER.md) | Optional container SQL Server and setup |
| [GitHub publication](GITHUB.md) | Security checklist and first-push instructions |
| [Postman](../postman/README.md) | Preserved 35 requests and variable-handling guidance |

**Scope:** authentication, people, companies, charges, payments and installments. Sales, inventory, electronic invoicing, organization tenancy, Angular web frontend remain roadmap work.

**Review note:** CI is configured to run non-SQL xUnit tests. Docker-only internal HTTP requires an explicit opt-in in Development, never production. The actual build, container startup and migrations still require execution on a developer machine.

- [Isolation and migration](ISOLATION.md): user ownership, legacy rows and session endpoints.
- [Architecture decisions](ARCHITECTURE-DECISIONS.md): microservices versus a modular monolith.
- [Resilience](RESILIENCE.md): current failures and future hosted operations.
