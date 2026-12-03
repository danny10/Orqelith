# Data model and migrations

## Storage ownership

Tramavirel uses SQL Server with independent EF Core 10 contexts and databases. SQL tables retain their configured names; mapped columns follow `UPPER_SNAKE_CASE` (including Identity inherited fields mapped through `AuthIdentityModel`). Dates generally use UTC for audit timestamps; monetary amounts use SQL precision `decimal(18,2)`.

| Database | DbContext | Main mapped tables |
| --- | --- | --- |
| `TramavirelAuthDb` | `AuthDbContext` | `Usuario`, `Rol`, `UsuarioRol`, `UsuarioClaim`, `UsuarioLogin`, `UsuarioToken`, `RolClaim`, `RefreshToken`, `Organizacion`, `Membresia` |
| `TramavirelClientesDb` | `ClientesDbContext` | `Persona`, `Empresa` |
| `TramavirelCobrosDb` | `CobrosDbContext` | `Cobro`, `IdempotencyRecord`, `Pago`, `OutboxEvent` |

### Core relationships

```mermaid
flowchart TD
    U[Auth: Usuario] -->|Identity roles| R[Auth: UsuarioRol / Rol]
    U -->|1 to many| RT[Auth: RefreshToken]
    P[Clientes: Persona] -->|1 to 0..1; shared PersonaId PK| E[Clientes: Empresa]
    C[Cobros: Cobro] -->|1 to many| PA[Cobros: Pago]
    C -->|1 to many| IK[Cobros: IdempotencyRecord]
    C -. logical PersonaId only .-> P
    C -. logical UsuarioId only .-> U
```

| Table | Main fields / constraints |
| --- | --- |
| `Usuario` | GUID user ID, email, password hash, active flag, name; managed with ASP.NET Core Identity |
| `RefreshToken` | `REFRESH_TOKEN_ID`, `USUARIO_ID`, unique `TOKEN_HASH` (SHA-256 hex), `EXPIRA_UTC`, `REVOCADO_UTC` |
| `Persona` | `PERSONA_ID`, `TIPO_PERSONA`, `TIPO_DOCUMENTO`, `NUMERO_DOCUMENTO`, names/`RAZON_SOCIAL`, contacts, `ACTIVO`; unique `(OrganizacionId, TipoDocumento, NumeroDocumento)` |
| `Empresa` | `PERSONA_ID` is both PK and FK to `Persona`; commercial name, legal representative, CIIU, registration and verification digit |
| `Cobro` | `COBRO_ID`, `PERSONA_ID`, `USUARIO_ID`, `TIPO_COBRO`, `VALOR_TOTAL`, `SALDO_PENDIENTE`, `ESTADO`, `MONEDA`, due date |
| `IdempotencyRecord` | `USUARIO_ID`, `CLAVE`, request SHA-256 hash, `COBRO_ID`; unique `(OrganizacionId, UsuarioId, Clave)` |
| `Pago` | `PAGO_ID`, `COBRO_ID`, `USUARIO_ID`, unique `(OrganizacionId, UsuarioId, ClaveIdempotencia)`, `TIPO_MOVIMIENTO`, `MONTO`, before/after balances and method/reference |

**Enums persisted as integers:** `TipoPersona` Natural=1, Juridica=2; `TipoCobro` Individual=1, Empresarial=2; `EstadoCobro` Pendiente=1, Parcial=2, Pagado=3, Anulado=4; `TipoMovimientoPago` Abono=1, PagoTotal=2.

**Integrity:** `Empresa` is an optional one-to-one extension of a legal `Persona`. `Pago` and `IdempotencyRecord` reference `Cobro` within CobrosDb; delete is restricted. Cross-service `PersonaId` and `UsuarioId` are not enforced by cross-database foreign keys.

## Migration chain

| Service | Migrations, in order |
| --- | --- |
| Auth | 20; `InitialCreate` … `20261201100000_DurablePasswordRecovery` |
| Clientes | 8; `InitialCreate` … `20261201110000_CanonicalDocumentIdentity` |
| Cobros | 10; `InitialCreate` … `20261130230000_FinancialIntegrityConstraints` |

Migrations are committed as C# source and **run manually**. They are not called automatically by `Program.cs`. From the solution root, after checking private connection configuration and the exact SQL target:

```powershell
dotnet tool restore
dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
dotnet ef database update --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
```

**Safety rule:** never run these commands on an unverified server or reuse a stored connection belonging to another project. Do not modify generated snapshots by hand. The bootstrap script `scripts/01_PrepararBases.ps1` can change local configuration and run migrations; it must not be used as a harmless check.

For model inspection without applying changes, run `dotnet ef migrations has-pending-model-changes` with the corresponding project, startup project and context. After an authorized update verify `__EFMigrationsHistory` and `/health/ready`. Downgrades require compatible code, keys and backup; never use a destructive downgrade to resolve schema differences. See [backup and recovery](BACKUP-RECOVERY.md).

## Administrative entities and events

`AuthDbContext`: `OrganizacionModulo`, `UnidadOrganizacional`, `AsignacionSucursal`, `EspacioPersonal`, `ReglaFlujo`, `SolicitudFlujo` and `AuditEvent`. Memberships connect accounts and organizations; personal space grants no business membership. Reissue preserves the preceding request. Charges adds tenant-scoped `OutboxEvent`; insertion accompanies payment and the context currently disallows updating/deleting events. Business operations are scoped by organization and, where applicable, owner. For existing installations, follow [backup and recovery](BACKUP-RECOVERY.md).

`Persona`, `Empresa` and `Cobro` have SQL-generated `ROW_VERSION rowversion NOT NULL` tokens. A fresh installation applies 20 Auth, 8 Clientes and 10 Cobros migrations (38 total).

Legacy installations may retain `OrqelithAuthDb`, `OrqelithClientesDb` and `OrqelithCobrosDb`; do not rename existing databases automatically.

## Schema

| Service | Concurrency migration | Fresh-installation migrations |
|---|---|---:|
| Auth | See administrative concurrency | 20 |
| Clientes | `20261128010000_ConcurrenciaClientes` | 8 |
| Cobros | `20261128010100_ConcurrenciaCobros` | 10 |

A fresh installation has 38 migrations. Commercial concurrency columns require no historical data normalization. Verify `HasPendingModelChanges`, migration and rollback with the SDK and an isolated SQL Server instance. Before updating an existing installation, back up and verify targets; any rollback requires authorization, stopped APIs and compatible code. To revert these specific concurrency migrations: Clientes to `20261122010000_IndicesListadosYAuditoria`, Cobros to `20261127140000_AmpliarNombreClienteCobro`. If later migrations exist, review order and impact before rolling back. Reapplication generates new tokens; close existing drafts. Do not remove business data. See [backup and recovery](BACKUP-RECOVERY.md).

Migration `20261201100000_DurablePasswordRecovery` adds Auth table `PasswordRecoveryRequest` with an encrypted address, expiration, attempt count and lease. Without the persistent Auth key ring the address cannot be recovered. Down drops pending requests; drain and back up before an authorized downgrade.

Document identity preserves the original number and uses a computed, indexed key scoped by organization and type. For CC, CE, PPT, DNI, CURP and NIT, ASCII spaces, dots and hyphens are ignored and letters are uppercased; leading zeros and all digits remain. PP, OTRO and unknown types stay opaque. The NIT verification digit remains separate. Migration aborts on legacy collisions or incompatible formats; it does not merge or rewrite customer records.

All 38 migrations were verified in Validation. `CK_Cobro_IMPORTES`, `CK_Cobro_MONEDA`, `CK_Pago_IMPORTES` and `CK_Pago_TIPO_MOVIMIENTO` enforce positive amounts, nonnegative balance and installment/full-payment consistency. For a different existing installation, check collisions, document characters/lengths and incompatible amounts before upgrading. Do not automatically repair records.
