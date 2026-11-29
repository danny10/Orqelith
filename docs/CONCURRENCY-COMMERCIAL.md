# Commercial concurrency — Delivery 1, package 1 (E1-P1)

[Español](CONCURRENCY-COMMERCIAL.es.md) · [API](API.md) · [Postman tests](../postman/TESTING-GUIDE.md)

Candidate based on the reconstruction of `160a877`. This does not certify builds, applied migrations, test execution or Git integration. Scope: Clients (ORQ-AUD-002) and Charge editing. Auth, administrative operations and shared Angular conflict handling remain open in E1; system-wide concurrency is not closed.

## Contract and decisions

- Persona, Empresa and Cobro have SQL Server generated `ROW_VERSION rowversion NOT NULL`. It is an opaque token, not a date, business order or permission. Read/create DTOs and lists return eight-byte Base64 tokens. Person and Charge PUTs require `rowVersion`; Company PUT also requires `empresaRowVersion`, explicitly `null` only when its detail was absent at read time. Creates do not require versions.
- After reading the authorized resource using existing organization, owner and permission checks, services compare the submitted version with the loaded one. Tracked EF entities retain the original concurrency value and include it in the UPDATE; `DbUpdateConcurrencyException` becomes HTTP 409. Company saves Person, Company and audits in one SaveChanges; legacy detail insertion races also return 409. Neither row is partially committed.
- Charge `ExecuteUpdateAsync` retains organization, owner and Pending-state predicates, adds version equality and checks affected rows. Audit and reading the resulting version occur within the transaction before commit. Payments retain conditional balance, idempotency and Outbox; no payment writes or cancellation behavior change. SQL Server changes the charge version when a payment updates the row.
- Invalid request: 400. Unauthorized resource with valid input: 404 (or 401/403 according to policy). Conflict: 409 ProblemDetails. Existing notifications occur only after successful actions. Never disclose unauthorized state or automatically retry with a new token.
- Coordinate consumers of all three PUTs. Commercial Angular forms are not implemented in the baseline; future forms keep the originally read token and preserve drafts on 409. Versions and technical IDs must not be visible. Cobros still consumes the reduced Clientes read DTO. No routes or authorization policies change.

## Schema

| Service | Proposed migration | Expected chain |
|---|---|---:|
| Auth | Unchanged | 17 |
| Clientes | `20261128010000_ConcurrenciaClientes` | 7 |
| Cobros | `20261128010100_ConcurrenciaCobros` | 9 |

Expected total: 33. The new columns require no historical data normalization. Migration and target models were prepared statically following previous models; verify `HasPendingModelChanges`, actual migration and rollback with SDK and real isolated SQL Server before integration. Do not apply to original before backup, validation and merge. Revert only with stopped APIs and compatible code: Clientes to `20261122010000_IndicesListadosYAuditoria`, Cobros to `20261127140000_AmpliarNombreClienteCobro`. Reapplication generates new tokens; close existing drafts. Do not revert other migrations or remove business data.

## Acceptance

- Run the full non-SQL xUnit suite and real isolated SQL tests with `scripts/EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1 -Run`. New tests cover invalid and stale versions, each row conflict, audit rollback, cross-endpoint editing, legacy details, concurrent charge edits and payment invalidating an edit; migration downgrade/reapplication and preservation of data are checked.
- Import the 207-request collection (10 additions) and empty environment. Run groups 03 and 04 after their prerequisites. New cases 03.05a–c, 03.08a–d and 04.17a–c verify 409, 400 and preserved data/versions; 18.04 still expects 404. Use isolated synthetic data only. Never Run all.
- Run Auth, Clientes, Cobros and Angular regression, formatting, lint, build, dependency audit and Gitleaks. A single automated test cannot replace other controls.
- Compare baseline hashes with the Git export, back up and synchronize only authorized files. Do not modify original until validation and PR. No workflow, JWT, MFA, CORS, Docker, index or dependency change. Preserve six closed findings and earlier exclusions.
