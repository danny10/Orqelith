# Migraciones EF Core / EF Core migrations — OrqelithAuth

Conjunto vigente / Current set: **20 migraciones / migrations**. Última / Latest: `20261201100000_DurablePasswordRecovery`.

`20261130190000_MfaReplayAndRecovery`: estado de no reutilización TOTP, hashes de recuperación y retirada de `clientes.read` de Operador/Consulta. `20261201100000_DurablePasswordRecovery`: cola persistente con dirección cifrada. / TOTP replay state, recovery hashes, removal of `clientes.read` from Operator/Consulta, and durable recovery queue with encrypted address.

No generar otra migración inicial ni editar snapshots manualmente. Identificar instancia, base, configuración y contexto efectivos; aplicar únicamente migraciones pendientes autorizadas con respaldo verificado. / Do not regenerate an initial migration or edit snapshots manually. Verify the effective server, database, configuration and context; apply only authorized pending migrations with verified backup.

Desde la raíz, únicamente con la conexión de destino confirmada / From the root, only with the target connection confirmed:

```powershell
dotnet ef migrations has-pending-model-changes --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
```

La actualización es una operación de escritura; no ejecutarla para comprobar el esquema. Validar la historia de EF y health/readiness. No revertir con pérdida de datos; usar respaldo, claves y código compatibles. / Updating writes data; do not run it just to inspect schema. Verify EF history and health/readiness. Avoid destructive downgrades; use compatible backups, keys and code.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md) · [Respaldo](../../docs/BACKUP-RECOVERY.es.md) · [Backup](../../docs/BACKUP-RECOVERY.md)
