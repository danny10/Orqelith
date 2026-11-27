# Technical closure — Phase 4 hardening

Date: 2026-11-27. Record before the final merge; not a production certification.

## Scope and baseline

Initial official baseline `e136197` (PRs #10 and #11). Branch `fase4/endurecimiento-preproduccion`. Six authorized findings were implemented in separate commits; formatting fixes for 005 were incorporated into that finding. Findings 002 (customer concurrency), 003 (session), 008 (mandatory SQL CI), 010 (indexes) and 011 (inter-service summary) were excluded. 002 will be addressed separately. Commercial UI development has not started.

| Finding | Commit | Scope |
|---|---|---|
| ORQ-AUD-004 | `5ecf250` | Charge customer name length: 241; widening migration |
| ORQ-AUD-001 | `ea440ea` | UUID normalization; no data changes |
| ORQ-AUD-005 | `32ceb5c` | Complete HTTP timeout; replaces 2fb0210 after formatting fix |
| ORQ-AUD-006 | `6ff3b9f` | Stale HTTP errors; 12 Angular tests |
| ORQ-AUD-007 | `af3a497` | Commercial tests using real migrations |
| ORQ-AUD-009 | `62e08ff` | Read-query cancellation only; middleware |

## Evidence and limitations

- GitHub screenshots: Backend CI #42, Frontend CI #34 and Security #34 succeeded for `62e08ff`; all three workflows also succeeded for each earlier finding's final commit. SQL CI remains optional; workflow summaries do not establish that CodeQL ran.
- Project owner confirmation: builds, xUnit, Vitest, isolated SQL, formatting/lint and Gitleaks completed without reported failures at each closure. 287/287 non-SQL xUnit tests were observed for 006; 308 non-SQL xUnit and 116 Vitest tests are expected at 009 closure, not a captured final count. Do not add repeated runs or claim an undocumented SQL total.
- Original Charges database: migration `20261127140000_AmpliarNombreClienteCobro` observed, eight migrations and `NOMBRE_CLIENTE nvarchar(241) NOT NULL`. Expected total across services: 31 (17/6/8), no new migrations in the other five findings.
- Before 001: 6 canonical keys in IdempotencyRecord and 4 in Pago, zero noncanonical, empty, duplicate or unrecognized keys; two records without an organization per table preserved. Historical data changes were not authorized. Check any other database before applying the change.
- SHA-256 checks per delivery, respectively: 42/42, 24/24, 9/9, 9/9, 24/24 and 87/87. These are repeated checks of authorized files across three projects, not unique files. Static package reconstruction: 65 entries, 51 unique paths (43 changed and 8 new), chained hashes; not proof of the entire local tree or remote commit.
- File backups and SQL backups before 004 confirmed by the project owner. RESTORE VERIFYONLY is not a test restore. Preserve private settings, secrets, data and MFA storage.
- Gitleaks without reported findings on accessible refs and publishing tree; repeat before merging and sharing access. This is not a guarantee of zero secrets or coverage of inaccessible remote refs. Rotate any real credential found and grant least privilege.

## Open items and delivery conditions

Merge through a PR after branch and documentation verification; verify CI on main, export the merged commit and check all three projects. Do not change workflows, indexes or unrelated HTTP contracts. The main collection retains 197 requests; static review and guide updated, complete execution pending. See [Postman guide](../postman/TESTING-GUIDE.md). Historical open items: manual cases 110–112 lack specific evidence, isolated fresh installation, test restore, dependencies/CodeQL review, effective production CORS/HTTPS/headers/proxy/rate limits and security. Operational SMTP and Outbox publisher/RabbitMQ remain pending. Measure before adding indexes. Commercial Phase 4 must preserve monetary precision, concurrency and existing contracts.
