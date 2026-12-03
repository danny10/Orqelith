# Migraciones EF Core / EF Core migrations — OrqelithClientes

Conjunto vigente / Current set: **8 migraciones / migrations**. Última / Latest: `20261201110000_CanonicalDocumentIdentity`.

Identidad documental canónica e índice único por organización/tipo; conserva el número original. Las colisiones o datos incompatibles requieren revisión antes de aplicar. / Canonical document identity and tenant/type unique index; original number retained. Review collisions or incompatible data before applying.

La guía de modelo de datos centraliza el procedimiento, comprobaciones de solo lectura, autorización y respaldo. No ejecutar una actualización como prueba. / The data-model guide centralizes the procedure, read-only checks, authorization and backup. Do not run an update as a test.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md) · [Respaldo](../../docs/BACKUP-RECOVERY.es.md) · [Backup](../../docs/BACKUP-RECOVERY.md)
