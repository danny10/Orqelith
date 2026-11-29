# Concurrencia administrativa — E1-P2

- `Membresia.RowVersion`: SQL Server rowversion, 8 bytes, Base64 en JSON. GET/listados autorizados devuelven `membresiaVersion`. Edición directa, edición de acceso y selección por lote requieren el token original. Las selecciones duplicadas se detectan por organización y usuario, no por token. El servidor verifica autorización antes del conflicto de recurso.
- Estado de cuentas: `versiones` es un objeto de usuario GUID a `ConcurrencyStamp`, con una entrada por usuario. La edición individual de datos mantiene su versión existente. Token ausente/inválido: 400; obsoleto: 409. La aplicación conserva las transacciones y comprobaciones de último administrador, acceso, revocación y auditoría. No reintentar automáticamente escrituras con una nueva versión.
- Migración ampliativa de Auth `20261128020000_ConcurrenciaMembresias` (18 migraciones; Clientes 7, Cobros 9 tras E1-P1). Validar `has-pending-model-changes` y SQL aislado. No migrar bases originales hasta aprobación funcional integral. Para revertir, usar backend compatible y respaldo; Down elimina solo columna de versión.
- Pruebas: dos contextos SQL, ABA (mismos valores con token distinto), edición directa y acceso, lote obsoleto y duplicados, cambio de cuenta obsoleto, regresiones de revocación, permisos y atomicidad; Vitest comprueba cuerpos HTTP. No se han ejecutado en esta preparación.
- E1-P3 debe cerrar el comportamiento UI de borradores/conflictos y la revisión de otros caminos de escritura. No implica aprobación de toda la concurrencia del ERP.

[Guía de aceptación integral E1-P3](CONCURRENCY-ACCEPTANCE.es.md).
