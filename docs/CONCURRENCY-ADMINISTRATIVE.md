# Administrative concurrency — E1-P2

- `Membresia.RowVersion`: SQL Server rowversion, eight bytes, Base64 in JSON. Authorized lists return `membresiaVersion`. Direct membership changes, access edits and batch selection require the original token. Duplicate selections are identified by organization and user, not by token. Authorization precedes resource conflict checks.
- Account state: `versiones` maps each selected user GUID to its Identity `ConcurrencyStamp`. Individual account editing retains its existing version. Missing/invalid token: 400; stale token: 409. Existing transactions, last-administrator, access, session revocation and audit checks are retained. Never retry writes automatically with a fresh version.
- Additive Auth migration `20261128020000_ConcurrenciaMembresias` (18 Auth migrations; 7 Clientes and 9 Cobros after E1-P1). Check pending model changes and isolated SQL. Do not migrate original databases before integrated functional acceptance. Downgrade only with a compatible backend and backup; Down drops the token column only.
- Tests: two SQL contexts, ABA (same values but different token), direct/access edits, stale and duplicate batch selections, stale account state, revocation/authorization/atomicity regressions; Vitest verifies HTTP bodies. Execution pending.
- E1-P3 must close UI draft/conflict behavior and remaining write-path review. This is not approval of ERP-wide concurrency.

[E1-P3 integrated acceptance guide](CONCURRENCY-ACCEPTANCE.md).
