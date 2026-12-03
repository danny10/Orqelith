# Software testing

## Local validation results

Documentation cutoff: December 3, 2026 (Colombia). Published technical revision: `9a35d67721c41aceba2f04ba815e9d35c1cdd77d` (PR #27). The December 2 full local validation relates to the code before the last corrections and its test environment; it is neither production certification nor a fresh full run on the latest commit.

| Suite | Passed executions |
|---|---:|
| Non-SQL xUnit (Auth 260, Clientes 130, Cobros 146) | 536 |
| Real SQL Server (Auth 20, Clientes 8, Cobros 14) | 42 |
| Vitest 4.1.12 (106 files) | 384 |
| Playwright with synthetic API | 6 |
| Playwright with isolated real APIs | 4 |
| **Full local validation total** | **972** |

Backend: 578/578, zero failures or not executed; real browser: 4/4, zero failures, skips or flaky cases. The synthetic browser summary does not detail skips. Candidate build and lint passed. 65 structural OpenAPI checks had no issues (not complete semantic equivalence) and 61 installer contract checks passed (not a fresh clean installation). These are recorded executions, not a count of unique cases.

### Subsequent targeted regression

On December 2, 29/29 selected xUnit executions (including real SQL concurrency and rollback) and 7/7 Vitest passed with no failures or skips, for transactional MFA recovery-code consumption audit and the Angular production-build CI gate. SDK 10.0.401, Node 26.13.1, restore, formatting and production build passed. Do not add these 36 executions to 972 as unique tests. No dependencies or migrations changed in this intervention.

### Coverage measured in the full local validation

| Component | Functional lines |
|---|---:|
| Auth | 3,697/5,495 (67.28%) |
| Clientes | 1,124/1,549 (72.56%) |
| Cobros | 1,147/1,671 (68.64%) |
| Angular | 57.12% |

Backend: union of unique lines (assembly, relative file, line) across xUnit and SQL, excluding migrations and identified generated files. Vitest V8: statements 49.42%, branches 52.57%, functions 53.60%. No combined backend branch coverage is inferred, percentages are not added across projects, and no new threshold is imposed. Coverage was not remeasured after the subsequent targeted regressions.

### Complementary verification

- Postman: 112 applicable requests manually passed, 3 not applicable because Global MFA was already configured; no Runner report. See the [current guide](../postman/TESTING-GUIDE.md). Do not repeat approved cases without a relevant change.
- Migrations: Auth 20, Clientes 8 and Cobros 10 (38 total). Verified in isolated databases and Validation; for Original, the owner supplied the December 2 report: four migrations applied, transaction committed, three verified SQL backups and MFA backup, no invalid/duplicate documents or incompatible financial amounts detected. Original startup, sign-in and views confirmed by the owner. This is not a fresh full-suite run.
- Security: 24 local generic-rejection measurements (median spread 4.59 ms, not constant-time certification); concurrent TOTP 200/401 and one session; 134 active log lines inspected without synthetic credential matches. Atomic rejection of incompatible data checked in isolated tests.
- Recovery: local SMTP with received message, single-use token, session revocation and new password; 30-minute expiration supported by a historical test. STARTTLS and external provider not tested; external email deferred.
- Local HTTPS with a validated ephemeral certificate, Secure/HttpOnly/SameSite Strict cookies and revocation. Three SQL backups restored, CHECKDB, counts and MFA with DPAPI under the same Windows account in isolated databases; not proof of cross-machine recovery or production.
- HS256/Dual/Final transition, refresh and revocation verified across the three isolated APIs; actual RS256 activation deferred.
- December 2 local audits: npm and NuGet reported no known vulnerabilities (735 npm dependencies and 7 .NET projects, including transitive NuGet packages with locked-mode restore). This does not guarantee absence of unknown vulnerabilities.
- Independent review completed: of 19 findings in review 3, 12 fully corrected, 6 preserved by explicit decision, 1 not verifiable (clean installation), and 0 incomplete findings, defects or regressions detected within that scope. Claude performed static analysis of a ZIP preceding PR #27 and did not execute tests. The other 71 findings were not reaudited in that review.

### GitHub Actions for the published revision

After PR #27 merged, the stated commit's results were verified: [Backend CI](https://github.com/danny10/Orqelith/actions/runs/47034779283), [Frontend CI](https://github.com/danny10/Orqelith/actions/runs/47034779280) and [Security](https://github.com/danny10/Orqelith/actions/runs/47034779330). Four successful jobs, zero failures and two skipped (CodeQL C# and JS/TS). Release build, non-SQL xUnit, isolated SQL integration, NuGet audit, formatting, ESLint, Angular production build, Vitest, npm audit, OpenAPI and Gitleaks steps passed. Do not attribute the 972 local executions or a new unverified test count to this CI run.

The owner confirmed the earlier clean installation; it was not repeated on PR #27 by explicit decision. Actual Docker execution, external SMTP, active RS256, Outbox publisher, distributed SignalR, automatic record deletion and production deployment/CD remain deferred. Private evidence stays outside the repository; do not publish sensitive logs, secrets or databases. No production certification is claimed.

## Reproducing tests and scope

Run only relevant scenarios in authorized environments. To consolidate coverage: `node scripts/consolidate-coverage.mjs <evidence-directory> <new-report.json>` (six project/mode folders with Cobertura and `vitest.log`). Real E2E uses isolated synthetic accounts and temporary SQL databases, never existing databases. `scripts/TEST_LOCAL_SETUP.ps1` checks installer contracts without reinstalling. Do not repeat suites or clean installation without a relevant change.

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

See the [Postman guide and request index](../postman/TESTING-GUIDE.md). Reproduce only relevant scenarios with fictional data and isolated databases.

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

Verify person, company, charge and membership conflicts; absent or stale versions, ABA, duplicate batch items, transactions, auditing and revocation. A concurrent payment can invalidate a charge edit. Verify that no partial changes are saved and stale writes are not automatically replayed with a new version. Use [Postman](../postman/TESTING-GUIDE.md) and isolated SQL tests.

Real browser tests require APIs and isolated temporary databases; use `playwright.real.config.ts` only after confirming the isolated environment. See the recorded validation results above; real browser execution is a separate check.
