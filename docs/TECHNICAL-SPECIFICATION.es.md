> **Referencia vigente (29/11/2026):** [Identidad, compatibilidad y evidencia de la versión base](IDENTITY.es.md). La base `c2a1702` (PR #23) tiene compilación Release local confirmada y CI previo aprobado (329 pruebas backend sin SQL y 33 SQL); el cambio de marca aún requiere validación. Los cortes anteriores se conservan como evidencia histórica.

# Especificación técnica vigente — Tramavirel

> **Corte: 27/11/2026, Fase 3 integrada en `main` mediante PR #10 (`400adab`).** 368 pruebas acumuladas y 49 regresiones focalizadas aprobadas; 30/30 migraciones del original. CI ejecutado aprobado; SQL/CodeQL omitidos. Revisión documental estática; instalación limpia y colección nueva pendientes de ejecución. [Evidencia](TESTING.es.md).

Tramavirel utiliza tres servicios .NET 10, EF Core 10.0.15 y SQL Server 2022, biblioteca Common y Angular/Material 22.3.0 con Vitest 4.1.12. Administra organizaciones, usuarios, MFA, sesiones, permisos, estructura, módulos, cuentas personales y aprobaciones. Backend de Clientes/Cobros/Pagos disponible, interfaces comerciales futuras. Cada servicio valida JWT HS256, contexto y políticas; SQL independiente, comunicación HTTP con JWT, transacciones locales e idempotencia. Outbox persiste eventos sin publicador. Correo real no operativo; activación administrativa sin SMTP. No se afirma producción certificada.

[Architecture](ARCHITECTURE.es.md) · [Structure](PROJECT-STRUCTURE.es.md) · [Features](FEATURES.es.md) · [Data model](DATA-MODEL.es.md) · [API](API.es.md) · [All HTTP routes](API-ROUTES.es.md) · [Security](SECURITY.es.md) · [Setup](SETUP.es.md) · [Postman](POSTMAN.es.md) · [Testing](TESTING.es.md) · [Roadmap](ROADMAP.es.md)
