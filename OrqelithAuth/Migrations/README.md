# Migraciones EF Core / EF Core migrations — OrqelithAuth

Conjunto vigente / Current set: **20 migraciones / migrations**. Última / Latest: `20261201100000_DurablePasswordRecovery`.

`20261130190000_MfaReplayAndRecovery`: estado de no reutilización TOTP, hashes de recuperación y retirada de `clientes.read` de Operador/Consulta. `20261201100000_DurablePasswordRecovery`: cola persistente con dirección cifrada. / TOTP replay state, recovery hashes, removal of `clientes.read` from Operator/Consulta, and durable recovery queue with encrypted address.

La guía de modelo de datos centraliza el procedimiento, comprobaciones de solo lectura, autorización y respaldo. No ejecutar una actualización como prueba. / The data-model guide centralizes the procedure, read-only checks, authorization and backup. Do not run an update as a test.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md) · [Respaldo](../../docs/BACKUP-RECOVERY.es.md) · [Backup](../../docs/BACKUP-RECOVERY.md)
