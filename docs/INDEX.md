> **Current cutoff: 2026-11-27, local validation.** 260 non-SQL xUnit and 104 Vitest tests passed; final audit, publication and hosted CI remain pending. [Evidence and limitations](TESTING.md).

> **Current security update:** [Security and acceptance guide](SECURITY-HARDENING.md). Includes general rate limiting, CSP, 30-minute recovery, 24-hour email confirmation, MFA data protection, Gitleaks, CodeQL and CI evidence. Conflicting historical instructions are superseded.

# Orqelith documentation index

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
