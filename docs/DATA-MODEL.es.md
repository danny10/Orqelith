# Modelo de datos y migraciones

## Bases y propietarios

Tramavirel utiliza tres bases SQL Server independientes, cada una con EF Core 10 y `DbContext` propio. Se conservan los nombres de tablas definidos en el mapeo y las columnas usan `UPPER_SNAKE_CASE`, incluidos los campos heredados de Identity configurados por `AuthIdentityModel`. Los campos de auditoría se manejan en UTC; los montos usan `decimal(18,2)`.

| Base | DbContext | Tablas principales |
| --- | --- | --- |
| `TramavirelAuthDb` | `AuthDbContext` | `Usuario`, `Rol`, `UsuarioRol`, `UsuarioClaim`, `UsuarioLogin`, `UsuarioToken`, `RolClaim`, `RefreshToken`, `Organizacion`, `Membresia` |
| `TramavirelClientesDb` | `ClientesDbContext` | `Persona`, `Empresa` |
| `TramavirelCobrosDb` | `CobrosDbContext` | `Cobro`, `IdempotencyRecord`, `Pago`, `OutboxEvent` |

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
| `Persona` | `PERSONA_ID`, tipo y número documento (índice único compuesto con organización), nombres/razón social, contacto, activo |
| `Empresa` | `PERSONA_ID` como PK/FK a `Persona`; nombre comercial, representante legal, CIIU, matrícula y dígito |
| `Cobro` | `COBRO_ID`, `PERSONA_ID`, `USUARIO_ID`, monto total, saldo, estado, moneda y vencimiento |
| `IdempotencyRecord` | Usuario, clave, hash de solicitud y cobro; índice único por `(OrganizacionId, UsuarioId, Clave)` |
| `Pago` | Cobro, usuario, clave de idempotencia única por organización y usuario, tipo, monto, saldos antes/después y referencia |

**Enumerados numéricos:** `TipoPersona` Natural=1, Juridica=2; `TipoCobro` Individual=1, Empresarial=2; `EstadoCobro` Pendiente=1, Parcial=2, Pagado=3, Anulado=4; `TipoMovimientoPago` Abono=1, PagoTotal=2.

`Empresa` complementa opcionalmente a `Persona` jurídica con relación 1:1. Los movimientos y registros de idempotencia referencian `Cobro` dentro de su base con eliminación restringida. `PersonaId` y `UsuarioId` no tienen FK entre bases independientes.

## Migraciones

| Servicio | Orden registrado |
| --- | --- |
| Auth | 20; `InitialCreate` … `20261201100000_DurablePasswordRecovery` |
| Clientes | 8; `InitialCreate` … `20261201110000_CanonicalDocumentIdentity` |
| Cobros | 10; `InitialCreate` … `20261130230000_FinancialIntegrityConstraints` |

Se ejecutan **manualmente**. `Program.cs` no aplica migraciones por sí mismo. Tras comprobar servidor, base y configuración privada:

```powershell
dotnet tool restore
dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
dotnet ef database update --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
```

**Precaución:** nunca ejecutar contra una instancia desconocida ni modificar conexiones guardadas de otros proyectos. No editar snapshots de EF a mano. El script `scripts/01_PrepararBases.ps1` **sí** puede modificar configuración local y aplicar migraciones; no es una verificación inocua.

Para inspeccionar el modelo sin aplicar cambios, ejecuta `dotnet ef migrations has-pending-model-changes` con el proyecto, startup project y contexto correspondientes. Tras una actualización autorizada verifica `__EFMigrationsHistory` y `/health/ready`. Las reversiones requieren código, claves y respaldo compatibles; no uses una reversión destructiva para resolver diferencias de esquema. Consulta [respaldo y recuperación](BACKUP-RECOVERY.es.md).

## Entidades administrativas y eventos

`AuthDbContext`: `OrganizacionModulo`, `UnidadOrganizacional`, `AsignacionSucursal`, `EspacioPersonal`, `ReglaFlujo`, `SolicitudFlujo` y `AuditEvent`. Las membresías vinculan cuentas con organizaciones; el espacio personal no concede pertenencia empresarial. La reemisión conserva la solicitud anterior. Cobros agrega `OutboxEvent` aislado por tenant; la inserción acompaña al pago y el contexto aún impide editar/eliminar eventos. Las operaciones de negocio se filtran por organización y, cuando aplica, propietario. Para actualizar o revertir una instalación existente, sigue [respaldo y recuperación](BACKUP-RECOVERY.es.md).

`Persona`, `Empresa` y `Cobro` incorporan `ROW_VERSION rowversion NOT NULL`; SQL Server genera el token opaco en inserciones y actualizaciones. La instalación nueva aplica 20 migraciones Auth, 8 Clientes y 10 Cobros (38 en total).

Los nombres anteriores `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb` se conservan en instalaciones existentes; no deben renombrarse automáticamente.

## Esquema

| Servicio | Migración de concurrencia | Migraciones de instalación nueva |
|---|---|---:|
| Auth | Véase concurrencia administrativa | 20 |
| Clientes | `20261128010000_ConcurrenciaClientes` | 8 |
| Cobros | `20261128010100_ConcurrenciaCobros` | 10 |

La instalación nueva contiene 38 migraciones. Las columnas de concurrencia comercial no requieren normalizar datos existentes. Verifica `HasPendingModelChanges`, aplicación y reversión mediante el SDK y una instancia SQL Server aislada. Antes de actualizar una instalación existente, respalda y verifica los destinos; cualquier reversión requiere autorización, APIs detenidas y código compatible. Para revertir específicamente estas migraciones de concurrencia: Clientes a `20261122010000_IndicesListadosYAuditoria`, Cobros a `20261127140000_AmpliarNombreClienteCobro`. Si existen migraciones posteriores, revisa el orden y el impacto antes de revertir. Reaplicar genera otros tokens: cierra borradores abiertos. No elimines datos comerciales. Consulta [respaldo y recuperación](BACKUP-RECOVERY.es.md).

La migración `20261201100000_DurablePasswordRecovery` añade la tabla Auth `PasswordRecoveryRequest` con dirección cifrada, expiración, contador y reserva. Sin claves del anillo Auth persistente no se puede recuperar la dirección. El Down elimina solicitudes pendientes: drenar y respaldar antes de una reversión autorizada.

La identidad documental conserva el número original y utiliza una clave calculada e indexada por organización y tipo. En CC, CE, PPT, DNI, CURP y NIT se ignoran espacios ASCII, puntos y guiones, y se usan mayúsculas; los ceros y dígitos se conservan. PP, OTRO y tipos desconocidos se mantienen como identificadores opacos. El dígito de verificación NIT sigue siendo un campo separado. La migración aborta ante colisiones o formatos históricos incompatibles; no fusiona ni reescribe clientes.

En Validación se verificaron las 38 migraciones. Las restricciones `CK_Cobro_IMPORTES`, `CK_Cobro_MONEDA`, `CK_Pago_IMPORTES` y `CK_Pago_TIPO_MOVIMIENTO` refuerzan importes positivos, saldo no negativo y coherencia entre abono/pago total. Para una instalación existente distinta, comprobar antes de migrar colisiones, caracteres/longitudes documentales e importes incompatibles. No corregir registros automáticamente.
