# Data model and migrations

## Storage ownership

Orqelith uses SQL Server with independent EF Core 10 contexts and databases. SQL tables retain their configured names; mapped columns follow `UPPER_SNAKE_CASE` (including Identity inherited fields mapped through `AuthIdentityModel`). Dates generally use UTC for audit timestamps; monetary amounts use SQL precision `decimal(18,2)`.

| Database | DbContext | Main mapped tables |
| --- | --- | --- |
| `OrqelithAuthDb` | `AuthDbContext` | `Usuario`, `Rol`, `UsuarioRol`, `UsuarioClaim`, `UsuarioLogin`, `UsuarioToken`, `RolClaim`, `RefreshToken` |
| `OrqelithClientesDb` | `ClientesDbContext` | `Persona`, `Empresa` |
| `OrqelithCobrosDb` | `CobrosDbContext` | `Cobro`, `IdempotencyRecord`, `Pago` |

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
| `Persona` | `PERSONA_ID`, `TIPO_PERSONA`, `TIPO_DOCUMENTO`, `NUMERO_DOCUMENTO`, names/`RAZON_SOCIAL`, contacts, `ACTIVO`; unique `(TipoDocumento, NumeroDocumento)` |
| `Empresa` | `PERSONA_ID` is both PK and FK to `Persona`; commercial name, legal representative, CIIU, registration and verification digit |
| `Cobro` | `COBRO_ID`, `PERSONA_ID`, `USUARIO_ID`, `TIPO_COBRO`, `VALOR_TOTAL`, `SALDO_PENDIENTE`, `ESTADO`, `MONEDA`, due date |
| `IdempotencyRecord` | `USUARIO_ID`, `CLAVE`, request SHA-256 hash, `COBRO_ID`; unique `(UsuarioId, Clave)` |
| `Pago` | `PAGO_ID`, `COBRO_ID`, `USUARIO_ID`, unique `(UsuarioId, ClaveIdempotencia)`, `TIPO_MOVIMIENTO`, `MONTO`, before/after balances and method/reference |

**Enums persisted as integers:** `TipoPersona` Natural=1, Juridica=2; `TipoCobro` Individual=1, Empresarial=2; `EstadoCobro` Pendiente=1, Parcial=2, Pagado=3, Anulado=4; `TipoMovimientoPago` Abono=1, PagoTotal=2.

**Integrity:** `Empresa` is an optional one-to-one extension of a legal `Persona`. `Pago` and `IdempotencyRecord` reference `Cobro` within CobrosDb; delete is restricted. Cross-service `PersonaId` and `UsuarioId` are not enforced by cross-database foreign keys.

## Existing migration chain (as observed in the ZIP)

| Service | Migrations, in order |
| --- | --- |
| Auth | `InitialCreate` → `NormalizarColumnasAuth` |
| Clientes | `InitialCreate` → `NormalizarColumnasYAgregarEmpresa` |
| Cobros | `InitialCreate` → `NormalizarColumnasCobros` → `AgregarPagosAbonos` |

Migrations are committed as C# source and **run manually**. They are not called automatically by `Program.cs`. From the solution root, after checking private connection configuration and the exact SQL target:

```powershell
dotnet tool restore
dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
dotnet ef database update --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
```

**Safety rule:** never run these commands on an unverified server or reuse a stored connection belonging to another project. Do not modify generated snapshots by hand. The bootstrap script `scripts/01_PrepararBases.ps1` can change local configuration and run migrations; it must not be used as a harmless check.
