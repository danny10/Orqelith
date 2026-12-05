# Local development guide

This guide covers day-to-day maintenance of an existing installation; use [SETUP](SETUP.md) for first-time download, installation and database creation. Do not rerun setup to start an existing installation.

## Requirements

- .NET SDK 10 and the repository-pinned local `dotnet-ef` tool (`dotnet tool restore`).
- SQL Server 2022 or another compatible SQL Server instance **owned for Tramavirel development**.
- Visual Studio / VS Code / CLI (optional); Git; optional Postman. Docker is optional; its containerized environment requires independent runtime verification.

## Private configuration (do not commit)

Each service reads its dedicated environment variable first and otherwise uses `ConnectionStrings:DefaultConnection` from private local configuration.

| Service | Connection variable | JWT settings |
| --- | --- | --- |
| Auth | `TRAMAVIREL_AUTH_DB_CONNECTION_STRING` | `Jwt__Issuer`, `Jwt__Audience`, `Jwt__Key`, optional `Jwt__AccessTokenMinutes` |
| Clientes | `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING` | Same signing settings |
| Cobros | `TRAMAVIREL_COBROS_DB_CONNECTION_STRING` | Same signing settings; plus `Services__ClientesBaseUrl` |

Configure `Services:ClientesBaseUrl` for Cobros to `http://localhost:5102/` **only for local Development**, or use a valid HTTPS endpoint in other environments. Never put real usernames, passwords, access tokens or signing keys in the repository. `appsettings.Development.example.json` provides a template but is **not** a usable credentials file.

## Run APIs locally

1. Work in a separate Tramavirel SQL instance/connection; do not change any other saved SSMS connection.
2. Set private connection variables and JWT settings for each process. Ensure Issuer, Audience and Key match in all three APIs.
3. From solution root: `dotnet restore Orqelith.sln`; restore the tool with `dotnet tool restore` when migrations are needed.
4. **Only when intentionally updating Tramavirel databases**, run the three `dotnet ef database update` commands in [Data model](DATA-MODEL.md). Review the target of each command first.
5. Use the shared Visual Studio launch profile or start the APIs with `dotnet run --project ./OrqelithAuth --launch-profile http` (and similarly Clientes, Cobros).
6. Open `http://localhost:5101/swagger`, `http://localhost:5102/swagger`, `http://localhost:5103/swagger` in Development. Check `GET /health` (process liveness) and `GET /health/ready` (dependency readiness) on each port.
7. Import `postman/Orqelith.postman_collection.json` for an ordered demonstration. Use only invented data, and clear session values before re-exporting.

## Work conventions

- Keep controllers focused on transport/authorization. Business rules belong in Services; persistence in Repositories; map API shapes through DTOs and Mappers.
- Do not directly access another API's database. Use documented contracts/HTTP to cross service boundaries.
- Use explicit migrations, with reviewed scripts and safe targeting; never regenerate initial migrations over existing tables.
- Put no secrets in source, committed settings, examples or logs. Do not check in `bin/`, `obj/`, `.vs/`, archives or local databases.

## CI and containers

`.github/workflows/ci.yml` restores dependencies, builds Release and runs non-SQL xUnit tests and, in a separate job, isolated SQL integration automatically on push and pull request. See [Testing](TESTING.md). [Docker Compose](DOCKER.md) provides an optional, independent SQL Server container. The Cobros-to-Clientes internal HTTP exception is limited to an explicitly enabled development-only Docker environment; production still requires HTTPS. Container execution has not been validated here. Working database migrations remain manual and require authorization. TRAMAVIREL remains a local development project; production deployment and CD are deferred until an approved environment and operational requirements are defined.

## Frontend license policy

From `frontend`, with Node.js 26.13.1 and npm 11.20.0 (validated local environment), run `npm.cmd ci`, `npm.cmd run licenses:test`, `npm.cmd run licenses` and `npm.cmd audit --audit-level=low`. On Linux use `npm` instead of `npm.cmd`. The `frontend.yml` workflow runs license tests and policy checks after dependency installation, retaining its existing audit threshold.

The native Node.js and npm check replaces `license-checker` without adding dependencies. It checks the v3 lockfile, including transitive and optional dependencies, compares installed metadata and checks tree problems using `npm ls`. Only the project root is excluded. The policy accepts MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, 0BSD, BlueOak-1.0.0, MPL-2.0, Python-2.0, CC-BY-4.0, CC-BY-3.0, CC0-1.0 and the explicit expressions Apache-2.0 AND BSD-3-Clause and MIT AND CC-BY-3.0. New or unknown expressions require review; do not broaden the policy to pass CI. Missing optional dependencies are allowed, but their lockfile licenses are checked.

The JSON report and exit code provide audit evidence. This check does not certify legal texts or replace review of notices, attribution, distribution obligations and MPL-2.0-covered files before distribution. It does not change TRAMAVIREL's proprietary license. npm audit results reflect known advisories at execution time.

## Approved formatting

C#: four spaces, recommended 120 characters; `.editorconfig` and `dotnet format whitespace` excluding migrations, snapshots and generated source. Do not apply `dotnet format style` indiscriminately. Angular: [Frontend](FRONTEND.md) configuration and `npm.cmd run format:check`. Preserve `package-lock.json` and dependencies during formatting. Review differences and use separate format commits; do not rely solely on `git diff -w`. Hooks and CI format gates present; configure the local editor. Do not regenerate keys, migrations or MFA to start an existing installation.

## Current references

[Setup](SETUP.md) · [Project structure](ARCHITECTURE.md#repository-structure) · [Postman](../postman/TESTING-GUIDE.md) · [HTTP route inventory](API-ROUTES.md) · [Backup and recovery](BACKUP-RECOVERY.md).

## Version management

GitHub stores source, migrations, tests, scripts and documentation; it does not host SQL databases or APIs. Download from `main` using the [setup guide](SETUP.md). To maintain the project:

1. Work on a focused branch based on the approved revision.
2. Review the diff, licenses, dependencies, configuration and applicable migrations.
3. Run applicable tests and CI checks.
4. Open a PR with scope, impact, rollback and verified results; merge only after review and approval.
5. Identify the release by commit and maintain the CHANGELOG.

Exclude private settings, credentials, logs, backups and real data. Review the tree and history for secrets before sharing. Documentation-only updates require no migrations.
