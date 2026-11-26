> **Current status (2026-11-25):** [Technical acceptance and production checklist](ACCEPTANCE-2026-11-25.md). 225/225 automated tests passed, none failed or skipped; prior NuGet/npm audits found no vulnerabilities (before the refresh fix). This cutoff supersedes conflicting historical counts and open items.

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

SQL-tagged tests are decorated with `[Trait("Category", "SqlServer")]`, and their custom fact attributes skip execution until `ORQELITH_ENABLE_SQL_TESTS=1`. They also require `ORQELITH_TEST_SQL_CONNECTION` for a **local SQL Server instance**. Tests replace the database/catalog name with a freshly generated `OrqelithAuthTests_*` or `OrqelithCobrosTests_*` database and delete that temporary database in cleanup.

**Warning:** running these tests creates and deletes SQL databases by design. Use only an isolated local instance you control, with a suitable account. Never run them against existing Orqelith working databases, client data, production or remote servers. Read the relevant test class before opting in.

Illustrative execution command **only after independent verification of the test connection**:

```powershell
$env:ORQELITH_ENABLE_SQL_TESTS = '1'
# Supply ORQELITH_TEST_SQL_CONNECTION privately for a safe local test instance.
dotnet test Orqelith.sln --filter "Category=SqlServer"
```

Unset the test variables afterward. Do not include credentials in documentation, command history or screenshots. Record executed command, date, environment and summary if you want to claim a fresh pass in a README or interview.

## Latest full run

173 xUnit and 52 Vitest tests passed (225/225), including isolated SQL with no skips. See [exact results and scope](ACCEPTANCE-2026-11-25.md). The November 25 delivery script `VALIDAR_CAMBIOS.ps1` produces three TRX files in TestResults; it is not a permanent repository script unless subsequently added. For Angular: `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test`. Review audits with `dotnet list Orqelith.sln package --vulnerable --include-transitive` and `npm.cmd audit` from frontend.
