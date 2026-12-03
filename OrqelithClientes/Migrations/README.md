# Migraciones EF Core / EF Core migrations — OrqelithClientes

Conjunto vigente / Current set: **8 migraciones / migrations**. Última / Latest: `20261201110000_CanonicalDocumentIdentity`.

Identidad documental canónica e índice único por organización/tipo; conserva el número original. Las colisiones o datos incompatibles requieren revisión antes de aplicar. / Canonical document identity and tenant/type unique index; original number retained. Review collisions or incompatible data before applying.

No generar otra migración inicial ni editar snapshots manualmente. Identificar instancia, base, configuración y contexto efectivos; aplicar únicamente migraciones pendientes autorizadas con respaldo verificado. / Do not regenerate an initial migration or edit snapshots manually. Verify the effective server, database, configuration and context; apply only authorized pending migrations with verified backup.

Desde la raíz, únicamente con la conexión de destino confirmada / From the root, only with the target connection confirmed:

```powershell
dotnet ef migrations has-pending-model-changes --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
```

La actualización es una operación de escritura; no ejecutarla para comprobar el esquema. Validar la historia de EF y health/readiness. No revertir con pérdida de datos; usar respaldo, claves y código compatibles. / Updating writes data; do not run it just to inspect schema. Verify EF history and health/readiness. Avoid destructive downgrades; use compatible backups, keys and code.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md) · [Respaldo](../../docs/BACKUP-RECOVERY.es.md) · [Backup](../../docs/BACKUP-RECOVERY.md)
