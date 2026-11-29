> **Current reference (2026-11-29):** [Identity, compatibility and baseline evidence](IDENTITY.md). Baseline `c2a1702` (PR #23) has confirmed local Release build and prior CI results (329 non-SQL backend tests and 33 SQL tests); the rebranding still requires validation. Earlier cutoffs are retained as historical evidence.

> **Historical E1-R9 / E6 status (2026-11-29):** 12/12 blocks and 40/40 P01–P03 requests passed; 551/551 non-SQL automated tests. See [record and pending items](VALIDACION-E1-R9.md). C# formatting and clean E5 source Gitleaks scan passed; original installation updated, 34/34 migrations and local startup confirmed. Earlier figures are historical. Hosted CI, Git history scan, CodeQL, isolated SQL tests, clean install and production remain pending.

> **Engineering cutoff 2026-11-27:** Phase 3 merged into `main` (`e136197`, PRs #10 and #11). Six hardening fixes locally validated and published on `fase4/endurecimiento-preproduccion` through `62e08ff`; final merge pending at the time of this record. [Phase 4 hardening record](ENDURECIMIENTO-FASE4.md). Earlier counts are historical.

> **Cutoff: 2026-11-27, Phase 3 merged into `main` via PR #10 (`400adab`).** 368 cumulative tests and 49 focused regressions passed; 30/30 original migrations. Executed CI checks passed; SQL/CodeQL skipped. Documentation static review; fresh installation and new collection not yet run. [Evidence](TESTING.md).

> **Current security update:** [Security and acceptance guide](SECURITY-HARDENING.md). Includes general rate limiting, CSP, 30-minute recovery, 24-hour email confirmation, MFA data protection, Gitleaks, CodeQL and CI evidence. Conflicting historical instructions are superseded.

# Tramavirel documentation index

> **Current update:** [Organization administration](ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Español](INDEX.es.md) · [Home](../README.md)

These docs describe the **current backend** and explicitly distinguish implemented functionality from planned work.

1. [Step-by-step local setup](SETUP.md) — Windows without Docker, SQL Server, private configuration, MFA.
2. [Postman guide](POSTMAN.md) — complete collection, variables, execution order, expected responses.
3. [Architecture](ARCHITECTURE.md) — service boundaries and HTTP calls.
4. [Security and multi-tenancy](SECURITY.md) — sessions, roles, permissions, MFA, tenant isolation.
5. [Data model](DATA-MODEL.md) — three independent databases and main entities.
6. [API overview](API.md) — functional groups and example endpoints.
7. [Testing](TESTING.md) — automated, manual and pending checks.
8. [Mail and tokens](MAIL.md) — optional Mailpit, production SMTP and open items.
9. [Roadmap](ROADMAP.md) — implemented, needs validation, planned.
10. [GitHub publishing](PUBLISH.md) — export actual local code and safety checklist.
11. [Portfolio overview](PORTFOLIO.md) — purpose, architecture and demo.
12. [Troubleshooting](TROUBLESHOOTING.md).

## Additional engineering review

- [Audit status](AUDIT-STATUS.md)
- [Indexes and SQL tests](DATABASE-VALIDATION.md)
- [Real-time roadmap](REALTIME-PLAN.md)


## Secure session transport and acceptance
See [hardening and acceptance](HARDENING.md). JSON refresh is Development-only for non-browser clients; Angular uses an HttpOnly cookie.


## Current Phase 3 references

- [Features and limits](FEATURES.md)
- [Emerald frontend](FRONTEND.md)
- [Development and formatting](DEVELOPMENT.md)
- [November 27 evidence](TESTING.md)

Dated reviews are historical evidence, not current status. Older specification documents may contain superseded plans; consult the current references first.


## Current references

[Setup](SETUP.md) · [Project structure](PROJECT-STRUCTURE.md) · [Postman](POSTMAN.md) · [HTTP route inventory](API-ROUTES.md) · [Backup and recovery](BACKUP-RECOVERY.md).

Real mail delivery pending; SMTP is not required. The setup and administrative activation guide supersede older instructions. PR #10 merged; new Postman review pending execution.

- [Commercial concurrency E1-P1](CONCURRENCY-COMMERCIAL.md) — candidate based on 160a877, validation pending.
