# Migraciones EF Core / EF Core migrations — OrqelithClientes

Migraciones existentes y versionadas; no volver a generar `InitialCreate` ni editar snapshots manualmente. / Existing versioned migrations; do not regenerate `InitialCreate` or hand-edit snapshots.

Las migraciones se aplican **manualmente**, solo después de comprobar la instancia, base y configuración privada de Tramavirel. / Apply migrations **manually**, only after reviewing the target Tramavirel server/database and private settings.

```powershell
dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
```

**Atención / Warning:** `scripts/01_PrepararBases.ps1` puede escribir configuración local y aplicar migraciones; no ejecutarlo como prueba de lectura. / The bootstrap script can write local settings and apply migrations; it is not a read-only check.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md)

E1-P1: `20261128010000_ConcurrenciaClientes` agrega `ROW_VERSION` sin eliminar datos. Reversión solo con aplicaciones detenidas, respaldo, código anterior compatible y destino verificado: `20261122010000_IndicesListadosYAuditoria`. Las versiones anteriores dejan de ser válidas tras la reversión/reaplicación. Pendiente de validar el modelo y migraciones reales en SQL aislado. / Adds `ROW_VERSION` without deleting business data. Revert only with stopped applications, backup, compatible old code and verified target; old edit tokens are invalidated. Real SQL/model validation pending.
