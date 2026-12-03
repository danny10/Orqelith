# Migraciones EF Core / EF Core migrations — OrqelithCobros

Conjunto vigente / Current set: **10 migraciones / migrations**. Última / Latest: `20261130230000_FinancialIntegrityConstraints`.

Restricciones CHECK de importes, saldo, moneda y tipo de movimiento; no modificar datos para eludirlas. / CHECK constraints for amounts, balance, currency and movement type; do not alter data to bypass them.

La guía de modelo de datos centraliza el procedimiento, comprobaciones de solo lectura, autorización y respaldo. No ejecutar una actualización como prueba. / The data-model guide centralizes the procedure, read-only checks, authorization and backup. Do not run an update as a test.

[Modelo de datos](../../docs/DATA-MODEL.es.md) · [Data model](../../docs/DATA-MODEL.md) · [Respaldo](../../docs/BACKUP-RECOVERY.es.md) · [Backup](../../docs/BACKUP-RECOVERY.md)
