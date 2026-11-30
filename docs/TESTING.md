# formatting and clean E5 source Gitleaks scan passed; original installation updated, 34/34 migrations and local startup confirmed. Earlier figures are historical. Hosted CI, Git history scan, CodeQL, isolated SQL tests, clean install and production remain pending.

## Execution results

For commit `a92d7e3` (PR #25), Backend CI, Frontend CI and Security succeeded: restore, formatting, Release build, non-SQL xUnit, Angular build, Vitest, ESLint, NuGet/npm audits and Gitleaks. SQL integration and CodeQL were skipped in that run. Prior results remain historical records; repeated runs are not added together.

The local 2026-11-29 validation recorded 551/551 non-SQL automated tests and 40/40 targeted P01–P03 regression requests (12/12 blocks). The 40 requests relate to customer, charge and isolation regression in that specific campaign, not the total collection. See the [record](VALIDACION-E1-R9.md) and [prior acceptance](ACCEPTANCE-2026-11-25.md).

> **Engineering cutoff 2026-11-27:** Phase 3 merged into `main` (`e136197`, PRs #10 and #11). Six hardening fixes locally validated and published on `fase4/endurecimiento-preproduccion` through `62e08ff`; final merge pending at the time of this record. [Phase 4 hardening record](ENDURECIMIENTO-FASE4.md). Earlier counts are historical.

> **Current security update:** [Security and acceptance guide](SECURITY-HARDENING.md). Includes general rate limiting, CSP, 30-minute recovery, 24-hour email confirmation, MFA data protection, Gitleaks, CodeQL and CI evidence. Conflicting historical instructions are superseded.

# Automated testing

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

The committed `.github/workflows/ci.yml` restores, builds Release and runs non-SQL xUnit tests via `Category!=SqlServer`. SQL tests remain manual and opt-in.

## SQL integration tests: explicit opt-in only

**ORQ-AUD-007:** Clientes and Cobros integration tests create temporary schemas using `MigrateAsync()` instead of `EnsureCreatedAsync()`. They check that the model has no pending changes, migrations are present, no migrations are pending and applied history matches available migrations. The ORQ-AUD-004 upgrade/downgrade regression test remains intact. Auth and CI workflows are unchanged. Execution remains explicit and isolated.

SQL-tagged tests are decorated with `[Trait("Category", "SqlServer")]`, and their custom fact attributes skip execution until `ORQELITH_ENABLE_SQL_TESTS=1`. They also require `ORQELITH_TEST_SQL_CONNECTION` for a **local SQL Server instance**. Tests replace the database/catalog name with a freshly generated `OrqelithAuthTests_*`, `OrqelithClientesTests_*` or `OrqelithCobrosTests_*` database and delete that temporary database in cleanup.

**Warning:** running these tests creates and deletes SQL databases by design. Use only an isolated local instance you control, with a suitable account. Never run them against existing Tramavirel working databases, client data, production or remote servers. Read the relevant test class before opting in.

Illustrative execution command **only after independent verification of the test connection**:

```powershell
$env:ORQELITH_ENABLE_SQL_TESTS = '1'
# Supply ORQELITH_TEST_SQL_CONNECTION privately for a safe local test instance.
dotnet test Orqelith.sln --filter "Category=SqlServer"
```

Unset the test variables afterward. Do not include credentials in documentation, command history or screenshots. Record executed command, date, environment and summary if you want to claim a fresh pass in a README or interview.

## Local evidence — 2026-11-27

| Check | Result |
|---|---|
| Non-SQL xUnit: Auth / Clientes / Cobros | 170 / 43 / 47 = 260 passed |
| Vitest | 29 files; 104 passed |
| Builds | .NET Release and Angular succeeded |
| Prettier and ESLint | Passed |
| Source transfer to validation | 450/450 matching hashes |

Total: 364 tests passed, none failed. The experimental `localStorage` warning did not prevent success. On November 26, 24/24 isolated SQL tests (15 Auth, 2 Clientes, 7 Cobros), 30 migrations and manual cases 001–109 were recorded. These are historical runs, not added to the 364. Cases 110–112 lack specific evidence. See [historical acceptance](ACCEPTANCE-2026-11-25.md). Do not repeat by default. Final-commit CI and final secret scanning remain pending. Dependency audits and original-project local acceptance succeeded. No production certification is claimed.

Development commands in frontend: `npm.cmd run format:check`, `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test`. NuGet/npm audit results must be dated; previous results are not inherited.

## Additional evidence - 2026-11-27

- Explicit HS256 JWT restriction: 4/4 new tests passed.
- Targeted security regression: 49/49 passed.
- 368 accumulated passing tests, not a single execution.
- NuGet and npm audits: zero known vulnerabilities detected.
- Original project transfer: 386 verified files.
- Original migrations: Auth 17/17, Clientes 6/6, Cobros 7/7.
- Original-project local functional acceptance confirmed.
- The 49 regression tests are not counted as new test cases.
- Hosted CI, final secret scanning and production controls remain pending.


## PR #10 closure

> **Cutoff: 2026-11-27, Phase 3 merged into `main` via PR #10 (`400adab`).** 368 cumulative tests and 49 focused regressions passed; 30/30 original migrations. Executed CI checks passed; SQL/CodeQL skipped. Documentation static review; fresh installation and new collection not yet run. [Evidence](TESTING.md).
Do not add the 49 targeted regressions to the 368 cumulative cases. Manual cases 110–112 lack specific evidence; SQL restore test, skipped CodeQL, fresh Postman run and production controls remain pending.
