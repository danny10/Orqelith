# Migraciones EF Core / EF Core migrations — OrqelithCobros

Conjunto vigente / Current set: **10 migraciones / migrations**. Última / Latest: `20261130230000_FinancialIntegrityConstraints`.

Restricciones CHECK de importes, saldo, moneda y tipo de movimiento; no modificar datos para eludirlas. / CHECK constraints for amounts, balance, currency and movement type; do not alter data to bypass them.

No generar otra migración inicial ni editar snapshots manualmente. Identificar instancia, base, configuración y contexto efectivos; aplicar únicamente migraciones pendientes autorizadas con respaldo verificado. / Do not regenerate an initial migration or edit snapshots manually. Verify the effective server, database, configuration and context; apply only authorized pending migrations with verified backup.

Desde la raíz, únicamente con la conexión de destino confirmada / From the root, only with the target connection confirmed:

```powershell
dotnet ef migrations has-pending-model-changes --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
dotnet ef database update --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
```

La actualización es una operación de escritura; no ejecutarla para comprobar el esquema. Validar la historia de EF y health/readiness. No revertir con pérdida de datos; usar respaldo, claves y código compatibles. / Updating writes data; do not run it just to inspect schema. Verify EF history and health/readiness. Avoid destructive downgrades; use compatible backups, keys and code.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md) · [Respaldo](../../docs/BACKUP-RECOVERY.es.md) · [Backup](../../docs/BACKUP-RECOVERY.md)
