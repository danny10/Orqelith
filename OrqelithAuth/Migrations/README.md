# Migraciones EF Core / EF Core migrations — OrqelithAuth

Migraciones existentes y versionadas; no volver a generar `InitialCreate` ni editar snapshots manualmente. / Existing versioned migrations; do not regenerate `InitialCreate` or hand-edit snapshots.

Las migraciones se aplican **manualmente**, solo después de comprobar la instancia, base y configuración privada de Tramavirel. / Apply migrations **manually**, only after reviewing the target Tramavirel server/database and private settings.

```powershell
dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
```

**Atención / Warning:** `scripts/01_PrepararBases.ps1` puede escribir configuración local y aplicar migraciones; no ejecutarlo como prueba de lectura. / The bootstrap script can write local settings and apply migrations; it is not a read-only check.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md)

## 20261124010000_InformacionOrganizacionesYAuditoria

Ampliación de Organizacion y AuditoriaAuth, índice de identificación, RowVersion y RefreshToken.CONTEXTO_ID. Requiere DuracionSesiones. Las sesiones anteriores deben iniciar sesión nuevamente. Verificar `dotnet ef migrations has-pending-model-changes` y pruebas SQL aisladas antes de actualizar. No ejecutar Down después de guardar datos sin respaldo. / Adds corporate data, audit and context version; existing sessions must log in again. Validate the model and isolated SQL tests before updating. Down is destructive.

## 20261128020000_ConcurrenciaMembresias

Agrega ROW_VERSION a Membresia sin modificar permisos ni datos históricos. Aplicar solo tras validar modelo y respaldar base; revertir a 20261126150000_AprobacionesDosEtapas únicamente junto con la versión compatible del backend. Down elimina solo el token, no restaura versiones anteriores. / Adds ROW_VERSION to Membresia without changing permissions or historical data. Apply after model checks and backup; downgrade to 20261126150000_AprobacionesDosEtapas only with compatible backend. Down drops the token, not restores historical token values.
