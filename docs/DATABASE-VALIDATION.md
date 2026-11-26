# SQL Server: indexes and isolated database tests

[Español](DATABASE-VALIDATION.es.md) · [Index](INDEX.md)

## Existing indexes
Yes. Identity and refresh tokens have indexes; `Persona` defines unique `IX_Persona_ORG_DOCUMENTO` over organization/document type/document number. `Pago` and `IdempotencyRecord` use unique organization/user/idempotency-key indexes, and payments have a `(COBRO_ID, FECHA_CREACION_UTC)` history index. `Cobro` has `PERSONA_ID` and `USUARIO_ID` indexes; `Membresia` has a user index and organization/user composite primary key.

Indexes alone do not demonstrate performance: their usefulness depends on data volume, query plans, cardinality and actual filters. Do not add arbitrary indexes for cosmetic reasons.

## Read-only index inventory
Run `scripts/DIAGNOSTICAR_INDICES_SQL.sql` on a local test instance using SSMS. Profile real queries and execution plans before deciding whether composite tenant-first indexes are necessary for list and audit workloads.

## Run opt-in isolated SQL tests
The tests generate and delete uniquely named temporary local test databases (never project databases). Requires Windows SQL authentication via current Windows identity and CREATE/DROP DATABASE privileges.

```powershell
dotnet restore Orqelith.sln
powershell -ExecutionPolicy Bypass -File .\scripts\EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1 -Run
```

To validate EF migrations (the integration tests use `EnsureCreated`, **not** migration application):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\VALIDAR_MIGRACIONES_SQL_AISLADAS.ps1 -Run
```

The migration script creates three random-suffixed databases and **leaves them for review**, so deletion is a separate explicit action. Never remove a business database.

Suggested additional verification: concurrency, tenant-scoped writes, audit writes and SQL performance with synthetic data and actual execution plans. **No new SQL test execution is claimed in this release.**
