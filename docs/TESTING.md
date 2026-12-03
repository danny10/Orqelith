# Software testing

## Local validation results

Cutoff: December 2, 2026 (Colombia). TRAMAVIREL local validation, not production certification. Results refer to two technical revisions identified by the SHA-256 of the canonical 899-file inventory (not Git commits):

- Phase 3, before PF-04/AF-01: `f05ea135b7cd488ee219ae35299b672f9bd51673a0005d0fe580853e41242b58`.
- After PF-04/AF-01: `956e6786659b804412915318ab40fb1f986dfd87a412f4c0fd1cc7d1686cb24c`. Subsequent documentation-only consolidation does not change this revision's executable code.

| Phase 3 suite | Passed |
|---|---:|
| Non-SQL xUnit (Auth 260, Clientes 130, Cobros 146) | 536 |
| Real SQL Server (Auth 20, Clientes 8, Cobros 14) | 42 |
| Vitest 4.1.12 (106 files) | 384 |
| Playwright with synthetic API | 6 |
| Playwright with isolated real APIs | 4 |
| **Phase 3 total** | **972** |

Source: `RESULTADO_REANUDADO_380987d0.json` and `vitest.log`. Backend: 578/578, zero failures and zero not executed; real browser: 4/4, zero failures, skips or flaky cases. The synthetic browser summary does not detail skips. Candidate build and lint passed. 65 structural OpenAPI checks had no issues (not complete semantic equivalence), and 61 installation contract checks passed (not a new clean installation). Do not add phases, checks, Postman requests or repeated executions as unique cases.

### Subsequent targeted regression: PF-04 and AF-01

`RESULTADO_PF04_AF01.json` (2026-12-02, 20:02 UTC): 29/29 selected xUnit tests including real SQL concurrency and rollback; 7/7 Vitest; zero failures and skips. SDK 10.0.401, Node 26.13.1, restore, formatting and Angular production build passed. All 11 files were applied and 899/899 final hashes verified. These 36 executions are recorded separately: **not 36 additional unique tests or a fresh full run of the 972**. The frontend workflow now requires `npm run build -- --configuration production`; remote GitHub Actions for this revision has not run. PF-04/AF-01 changed no dependencies or migrations.

### Coverage measured in phase 3

| Component | Functional lines |
|---|---:|
| Auth | 3,697/5,495 (67.28%) |
| Clientes | 1,124/1,549 (72.56%) |
| Cobros | 1,147/1,671 (68.64%) |
| Angular | 57.12% |

Backend: union of unique lines (assembly, relative file, line) across xUnit and SQL, excluding migrations and identified generated files. Vitest V8: statements 49.42%, branches 52.57%, functions 53.60%. No combined backend branch coverage is inferred, percentages are not added across projects, and no new threshold is imposed. Coverage was not remeasured after PF-04/AF-01.

### Complementary verification

- Current Postman: 115 requests, 22 folders and 105 example variables; 112 manually passed, 3 not applicable because Global MFA was already configured. Manual validation accepted by the owner; no Runner report. Do not run the whole collection automatically or repeat approved cases without cause.
- Migrations: Auth 20, Clientes 8, Cobros 10 (38 total), verified in Validation per the earlier record and in temporary databases per reports. PF-07 verified atomic rejection of incompatible data; no new preflight was added.
- PF-01: 24 local measurements, median spread 4.59 ms; generic messages, not constant-time certification. PF-02: concurrent TOTP 200/401 and one session. PF-05: 134 active log lines inspected with no synthetic credential matches; not external log certification.
- PF-03: password recovery through local SMTP with message received, single-use token, session revocation and new password; 30-minute expiration supported by a historical test. STARTTLS and an external provider were not tested. External email is deferred; not an installation or MFA prerequisite.
- PF-06: local HTTPS with validated ephemeral certificate, Secure/HttpOnly/SameSite Strict cookies and revocation. PF-08: three SQL backups restored, CHECKDB, counts and MFA using DPAPI under the same Windows account. Does not establish cross-machine recovery, production or external proxy behavior.
- PF-09: isolated HS256/Dual/Final transition, refresh and revocation across three APIs; actual RS256 activation deferred.
- SE-17: December 2 npm/NuGet reports found zero known reported vulnerabilities (735 npm dependencies and 7 .NET projects; NuGet included transitive packages, with locked-mode restore). Dependency manifests were unchanged by PF-04/AF-01. This is not a guarantee against unknown vulnerabilities or a substitute for future audits.

Additional private sources: `RESULTADO_PF01_PF05_PF11.json`, `RESULTADO_PF02_PF03_PF06_PF07_PF08.json`, `TRAMAVIREL_NPM_Audit.json` and the corrected NuGet report. Evidence is retained outside the repository; logs, secrets, databases and personal paths are not published. Independent review of the 19 partial findings is pending (phase 3); Docker, external SMTP, actual RS256 activation, Outbox publisher, distributed SignalR, automatic record deletion and production deployment/CD are deferred. No production performance or security certification is claimed.

## Reproducing tests and scope

The preceding three phases had separate runs; do not add them together. To consolidate coverage: `node scripts/consolidate-coverage.mjs <evidence-directory> <new-report.json>` (six project/mode folders with Cobertura and `vitest.log`). Real E2E uses isolated synthetic accounts and temporary SQL databases; never use existing databases. Do not repeat suites without relevant changes. `scripts/TEST_LOCAL_SETUP.ps1` checks installer contracts without reinstalling; a clean installation from the updated repository must be verified after authorized integration.

## Projects and coverage

Three xUnit test projects are present in the solution:

- `tests/OrqelithAuth.Tests`: Auth service, JWT validation/claims, role authorization and isolated refresh-token concurrency checks.
- `tests/OrqelithClientes.Tests`: person/company business rules, DTO validation and authorization attributes.
- `tests/OrqelithCobros.Tests`: charge/payment services, authorization, Clientes HTTP client behavior, balance operations and isolated SQL concurrency cases.

## Quick suite (non-SQL)

From solution root:

```powershell
dotnet test Orqelith.sln --filter "Category!=SqlServer"
```

The `.github/workflows/ci.yml` workflow retains the `verify` job for restore, Release build and xUnit tests via `Category!=SqlServer`. The separate `sql-integration` job runs automatically on `push` and `pull_request`; manual `workflow_dispatch` requires selecting `sql_tests=true`. It uses disposable SQL Server 2022 Developer on the runner, never working databases.

## SQL integration tests: explicit opt-in for local execution

Clientes and Cobros integration tests create temporary schemas using `MigrateAsync()` instead of `EnsureCreatedAsync()`. They check that the model has no pending changes, migrations are present, no migrations are pending and applied history matches available migrations. Migration upgrade and downgrade checks are also included. Execution is explicit and isolated.

SQL-tagged tests are decorated with `[Trait("Category", "SqlServer")]`, and their custom fact attributes skip execution until `ORQELITH_ENABLE_SQL_TESTS=1`. They also require `ORQELITH_TEST_SQL_CONNECTION` for a **local SQL Server instance**. Tests replace the database/catalog name with a freshly generated `OrqelithAuthTests_*`, `OrqelithClientesTests_*` or `OrqelithCobrosTests_*` database and delete that temporary database in cleanup.

**Warning:** running these tests creates and deletes SQL databases by design. Use only an isolated local instance you control, with a suitable account. Never run them against existing Tramavirel working databases, client data, production or remote servers. Read the relevant test class before opting in.

Illustrative execution command **only after independent verification of the test connection**:

```powershell
$env:ORQELITH_ENABLE_SQL_TESTS = '1'
# Supply ORQELITH_TEST_SQL_CONNECTION privately for a safe local test instance.
dotnet test Orqelith.sln --filter "Category=SqlServer"
```

Unset the test variables afterward. Do not include credentials in documentation, command history or screenshots. Record the executed command, date, environment and result summary.

## Frontend and static checks

From the `frontend` directory, with dependencies installed as described in [setup](SETUP.md):

```powershell
npm.cmd run format:check
npm.cmd run lint
npm.cmd run build -- --configuration production
npm.cmd test
npm.cmd test -- --coverage
```

## Functional and integration testing

See the [Postman guide](POSTMAN.md) and [request index](../postman/TESTING-GUIDE.md). Reproduce only relevant scenarios with fictional data and isolated databases.

Local installation verification includes database creation, migrations, startup of all three APIs and Angular, health endpoints and Global Administrator MFA setup. Follow the [setup guide](SETUP.md).

## Continuous integration

GitHub Actions runs build, formatting, automated testing, dependency audits and secret scanning checks. Consult runs associated with the commit being verified. The `sql-integration` job uses randomly generated per-run credentials, loopback access, readiness checks and temporary databases. Each of the three test projects must produce valid TRX evidence with passing tests and no failures or skips. The container and anonymous volumes are removed on completion; evidence is retained as an artifact for 14 days. Local SQL execution remains explicitly opt-in. Skipped CI checks do not count as executed checks. Actual CI execution must be verified after integrating the authorized workflow.

## Test records

For each execution, record the code revision, environment, commands and actual results in the engineering validation record. Never blindly repeat financial writes or publish secrets. Local validation does not constitute production certification.

## Indexes and SQL verification

## Existing indexes
Yes. Identity and refresh tokens have indexes; `Persona` defines two unique indexes filtered by `ORGANIZACION_ID IS NOT NULL`: `IX_Persona_ORG_DOCUMENTO` over `(ORGANIZACION_ID, TIPO_DOCUMENTO, NUMERO_DOCUMENTO)` and `IX_Persona_ORG_DOCUMENTO_NORMALIZADO` over `(ORGANIZACION_ID, TIPO_DOCUMENTO, DOCUMENTO_NORMALIZADO)`. The persisted computed column `DOCUMENTO_NORMALIZADO` removes spaces, dots and hyphens and converts to uppercase for CC, CE, PPT, DNI, CURP and NIT; other types preserve the original number. `CK_Persona_DOCUMENTO_NORMALIZADO` requires 1 to 30 uppercase ASCII alphanumeric characters for normalized types. See [data model](DATA-MODEL.md). `Pago` and `IdempotencyRecord` use unique organization/user/idempotency-key indexes, and payments have a `(COBRO_ID, FECHA_CREACION_UTC)` history index. `Cobro` has `PERSONA_ID` and `USUARIO_ID` indexes; `Membresia` has a user index and organization/user composite primary key.

Indexes alone do not demonstrate performance: their usefulness depends on data volume, query plans, cardinality and actual filters. Do not add arbitrary indexes for cosmetic reasons.

## Read-only index inventory
Run `scripts/DIAGNOSTICAR_INDICES_SQL.sql` on a local test instance using SSMS. Profile real queries and execution plans before deciding whether composite tenant-first indexes are necessary for list and audit workloads.

## Run opt-in isolated SQL tests
The tests generate and delete uniquely named temporary local test databases (never project databases). Requires Windows SQL authentication via current Windows identity and CREATE/DROP DATABASE privileges.

```powershell
dotnet restore Orqelith.sln
powershell -ExecutionPolicy Bypass -File .\scripts\EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1 -Run
```

To validate EF migrations (migration application is verified separately from repository-level schema creation):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\VALIDAR_MIGRACIONES_SQL_AISLADAS.ps1 -Run
```

The migration script creates three random-suffixed databases and **leaves them for review**, so deletion is a separate explicit action. Never remove a business database.

Suggested additional verification: concurrency, tenant-scoped writes, audit writes and SQL performance with synthetic data and actual execution plans. 

## Concurrency scenarios

Verify person, company, charge and membership conflicts; absent or stale versions, ABA, duplicate batch items, transactions, auditing and revocation. A concurrent payment can invalidate a charge edit. Verify that no partial changes are saved and stale writes are not automatically replayed with a new version. Use [Postman](POSTMAN.md) and isolated SQL tests.

Real browser tests require APIs and isolated temporary databases; use `playwright.real.config.ts` only after confirming the isolated environment. See the recorded validation results above; real browser execution is a separate check.
