# Modelo de datos y migraciones

## Bases y propietarios

Orqelith utiliza tres bases SQL Server independientes, cada una con EF Core 10 y `DbContext` propio. Se conservan los nombres de tablas definidos en el mapeo y las columnas usan `UPPER_SNAKE_CASE`, incluidos los campos heredados de Identity configurados por `AuthIdentityModel`. Los campos de auditoría se manejan en UTC; los montos usan `decimal(18,2)`.

| Base | DbContext | Tablas principales |
| --- | --- | --- |
| `OrqelithAuthDb` | `AuthDbContext` | `Usuario`, `Rol`, `UsuarioRol`, `UsuarioClaim`, `UsuarioLogin`, `UsuarioToken`, `RolClaim`, `RefreshToken` |
| `OrqelithClientesDb` | `ClientesDbContext` | `Persona`, `Empresa` |
| `OrqelithCobrosDb` | `CobrosDbContext` | `Cobro`, `IdempotencyRecord`, `Pago` |

```mermaid
flowchart TD
    U[Auth: Usuario] --> UR[UsuarioRol / Rol]
    U --> RT[RefreshToken]
    P[Clientes: Persona] -->|1 a 0..1; PK compartida PersonaId| E[Empresa]
    C[Cobros: Cobro] --> PA[Pago]
    C --> ID[IdempotencyRecord]
    C -. PersonaId lógico .-> P
    C -. UsuarioId lógico .-> U
```

| Tabla | Campos/reglas representativos |
| --- | --- |
| `Usuario` | GUID, email, hash de contraseña, nombre y estado activo; Identity |
| `RefreshToken` | `REFRESH_TOKEN_ID`, `USUARIO_ID`, `TOKEN_HASH` único, expiración y revocación UTC |
| `Persona` | `PERSONA_ID`, tipo y número documento (índice único compuesto), nombres/razón social, contacto, activo |
| `Empresa` | `PERSONA_ID` como PK/FK a `Persona`; nombre comercial, representante legal, CIIU, matrícula y dígito |
| `Cobro` | `COBRO_ID`, `PERSONA_ID`, `USUARIO_ID`, monto total, saldo, estado, moneda y vencimiento |
| `IdempotencyRecord` | Usuario, clave, hash de solicitud y cobro; índice único por `(UsuarioId, Clave)` |
| `Pago` | Cobro, usuario, clave de idempotencia única por usuario, tipo, monto, saldos antes/después y referencia |

**Enumerados numéricos:** `TipoPersona` Natural=1, Juridica=2; `TipoCobro` Individual=1, Empresarial=2; `EstadoCobro` Pendiente=1, Parcial=2, Pagado=3, Anulado=4; `TipoMovimientoPago` Abono=1, PagoTotal=2.

`Empresa` complementa opcionalmente a `Persona` jurídica con relación 1:1. Los movimientos y registros de idempotencia referencian `Cobro` dentro de su base con eliminación restringida. `PersonaId` y `UsuarioId` no tienen FK entre bases independientes.

## Migraciones presentes

| Servicio | Orden registrado |
| --- | --- |
| Auth | `InitialCreate` → `NormalizarColumnasAuth` |
| Clientes | `InitialCreate` → `NormalizarColumnasYAgregarEmpresa` |
| Cobros | `InitialCreate` → `NormalizarColumnasCobros` → `AgregarPagosAbonos` |

Se ejecutan **manualmente**. `Program.cs` no aplica migraciones por sí mismo. Tras comprobar servidor, base y configuración privada:

```powershell
dotnet tool restore
dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
dotnet ef database update --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
```

**Precaución:** nunca ejecutar contra una instancia desconocida ni modificar conexiones guardadas de otros proyectos. No editar snapshots de EF a mano. El script `scripts/01_PrepararBases.ps1` **sí** puede modificar configuración local y aplicar migraciones; no es una verificación inocua.
