> **Current reference (2026-11-29):** [Identity, compatibility and baseline evidence](IDENTITY.md). Baseline `c2a1702` (PR #23) has confirmed local Release build and prior CI results (329 non-SQL backend tests and 33 SQL tests); the rebranding still requires validation. Earlier cutoffs are retained as historical evidence.

> **Engineering cutoff 2026-11-27:** Phase 3 merged into `main` (`e136197`, PRs #10 and #11). Six hardening fixes locally validated and published on `fase4/endurecimiento-preproduccion` through `62e08ff`; final merge pending at the time of this record. [Phase 4 hardening record](ENDURECIMIENTO-FASE4.md). Earlier counts are historical.

> **Historical evidence (2026-11-25):** [Technical acceptance and production checklist](ACCEPTANCE-2026-11-25.md). 225/225 automated tests passed, none failed or skipped; prior NuGet/npm audits found no vulnerabilities (before the refresh fix). See the latest engineering cutoff for current status.

# Audit status — Tramavirel

> **Current update:** [Organization administration](ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Español](AUDIT-STATUS.es.md) · [Index](INDEX.md)

Cumulative organization administration candidate. Build and test before publication.

> **Historical record:** the 76 requests and `EnsureCreated` observation describe an earlier review. The baseline collection has 207 requests; P01–P03 (40) passed. Real EF migration tests were added in Phase 4, and the PR #23 SQL run passed (33/33). No full collection run or production certification is claimed.

## Static review and packaging
- Reviewed JWT/MFA/session controls, tenant filters, transactions, indexes, migrations, scripts, and repository layout.
- Excluded local Development settings, IDE files, binaries and backup folders.
- Replaced a stale Postman collection with the **76-request** multi-tenant collection.
- Updated `scripts/02_VerificarDatos.sql` to use actual `UPPER_SNAKE_CASE` database column names.
- CI now builds and runs non-SQL tests; isolated SQL tests are opt-in.

## Important verification boundary
The package creation environment could not execute .NET or SQL Server. This means a fresh Windows installation, database migrations, full integration tests, NuGet vulnerability checks and runtime behavior still require independent verification. `/health` reports liveness; `/health/ready` adds dependency readiness checks. Production verification remains required.

## Engineering follow-ups
- Enforce inbound TLS / trusted reverse proxy behavior in production.
- Prevent account-existence inference under SMTP failure during password reset initiation.
- Profile tenant-filtered listings and audit table queries before adding indexes.
- Exercise migrations separately: SQL tests using `EnsureCreated` do not test migration application.
- Verify package advisories and introduce database / Auth readiness checks.

**Scope:** work-in-progress backend portfolio, **not** a production security certification.
