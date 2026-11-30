> **Referencia vigente (29/11/2026):** [Identidad, compatibilidad y evidencia](docs/IDENTITY.es.md). Identidad TRAMAVIREL integrada en `17d1982` según evidencia del titular; resultados anteriores de `c2a1702` (PR #23) son históricos. Instalación limpia de esta revisión candidata pendiente de ejecución.

> **Corte histórico E1-R9 / E6 (29/11/2026):** 12/12 bloques y 40/40 solicitudes P01–P03 aprobados; 551/551 pruebas automatizadas no SQL. Consulte [acta y pendientes](docs/VALIDACION-E1-R9.es.md). Formato C# y Gitleaks del código limpio E5 aprobados; original actualizado, 34/34 migraciones y arranque local confirmado. Las cifras anteriores son históricas. CI remoto, historial Git, CodeQL, pruebas SQL aisladas, instalación limpia y producción pendientes.

> **Corte técnico 27/11/2026:** Fase 3 integrada en `main` (`e136197`, PR #10 y #11). Seis correcciones de endurecimiento validadas localmente y publicadas en la rama `fase4/endurecimiento-preproduccion` hasta `62e08ff`; integración final pendiente al redactar este registro. [Cierre técnico de Fase 4](docs/ENDURECIMIENTO-FASE4.es.md). Las cifras anteriores son históricas.

> **Corte: 27/11/2026, Fase 3 integrada en `main` mediante PR #10 (`400adab`).** 368 pruebas acumuladas y 49 regresiones focalizadas aprobadas; 30/30 migraciones del original. CI ejecutado aprobado; SQL/CodeQL omitidos. Revisión documental estática; instalación limpia y colección nueva pendientes de ejecución. [Evidencia](docs/TESTING.es.md).

> **Actualización de seguridad vigente:** [Guía de seguridad y aceptación](docs/SECURITY-HARDENING.es.md). Incluye rate limit general, CSP, recuperación de 30 min, confirmación de correo de 24 h, migración de secretos MFA, Gitleaks, CodeQL y evidencia CI. Las instrucciones anteriores que contradigan esta guía quedan sustituidas.

# Tramavirel — Plataforma empresarial multiempresa

![TRAMAVIREL — Enterprise Platform](docs/assets/tramavirel-logo.png)

[Licencia](LICENSE) · [Seguridad](SECURITY.md) · [Contribuciones](CONTRIBUTING.md)

> **Actualización vigente:** [Administración de organizaciones](docs/ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

**Español** · [English](README.md)

> Proyecto personal en desarrollo. Este repositorio muestra un backend y un frontend administrativo funcionales y sus decisiones de ingeniería; no se presenta como un producto SaaS desplegado ni como una plataforma comercial terminada.

Tramavirel es una plataforma de gestión para profesionales independientes y empresas. Permite administrar identidades, organizaciones, clientes naturales y jurídicos, cobros, pagos parciales o totales y saldos. La siguiente evolución contempla inventario, ventas, facturación, reportes, contabilidad, gestión de recursos humanos, nómina y nuevas interfaces comerciales. La fase administrativa Angular ya está implementada y validada localmente.

## Stack y módulos

La tabla usa los nombres de base de la **instalación nueva**. Las bases históricas `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb` no se renombran ni migran automáticamente. Los identificadores internos se conservan.

| Proyecto | Responsabilidad | Base de datos |
|---|---|---|
| `OrqelithAuth` | Usuarios, roles, MFA, sesiones, organizaciones y membresías | `TramavirelAuthDb` |
| `OrqelithClientes` | Personas y empresas cliente, filtradas por organización | `TramavirelClientesDb` |
| `OrqelithCobros` | Cobros, pagos, abonos, saldos, movimientos e idempotencia | `TramavirelCobrosDb` |
| `OrqelithCommon` | JWT, autorización, excepciones y utilidades compartidas | Sin base propia |

**Tecnología:** Angular/Material 22.3.0 · TypeScript · Vitest 4.1.12 · .NET 10 · ASP.NET Core · EF Core 10 · SQL Server · Identity · JWT/refresh rotation · TOTP MFA · Serilog · Swagger/OpenAPI · xUnit · Postman. SQL Server se ejecuta de forma local o independiente; **Docker es opcional**.

## Funcionalidades implementadas

- Alta administrativa, login y cambio obligatorio de contraseña inicial. Registro público denegado. El adaptador Mailpit/SMTP existe, pero los flujos de entrega están deshabilitados por defecto; correo real pendiente.
- Autenticación JWT y rotación de refresh tokens; revocación de sesiones, logout y logout global.
- MFA verificado al inicio de la sesión; JWT 15 min, inactividad 30 min, máximo 8 h; bloqueo tras cinco fallos.
- Organizaciones y membresías; aislamiento por organización en consultas y operaciones de negocio, más trazas de auditoría.
- Clientes naturales y empresas cliente (distintos de las organizaciones que utilizan la plataforma).
- Cobros por cliente, pagos y abonos transaccionales, control de sobrepago, saldos, historial e idempotencia.

## Inicio rápido — Windows, sin Docker

Sigue [instalación completa](docs/SETUP.es.md): instala requisitos, configura variables SQL y JWT, aplica migraciones, crea primer Global offline, inicia API, activa MFA, prueba Postman y ejecuta Angular. La ruta nueva automatiza instalación, bootstrap y arranque de las tres API y Angular; requiere validación limpia. No requiere SMTP. Para actualización sin pérdida de datos consulta [respaldos](docs/BACKUP-RECOVERY.es.md).

## Probar con Postman

Incluye 207 solicitudes en 26 carpetas, entorno importable sin secretos y [guía numerada](docs/POSTMAN.es.md). [Índice por solicitud](postman/TESTING-GUIDE.es.md) · [Matriz de rutas](docs/API-ROUTES.es.md). Solo SQL de validación aislado; nunca Run all. P01–P03 aprobados (40/40); ejecución limpia de toda la colección no acreditada.

## Documentación ES / EN

[Índice](docs/INDEX.es.md) · [Arquitectura](docs/ARCHITECTURE.es.md) · [Instalación](docs/SETUP.es.md) · [Postman](docs/POSTMAN.es.md) · [Seguridad](docs/SECURITY.es.md) · [Modelo de datos](docs/DATA-MODEL.es.md) · [API](docs/API.es.md) · [Pruebas](docs/TESTING.es.md) · [Correo](docs/MAIL.es.md) · [Roadmap](docs/ROADMAP.es.md) · [Guía de GitHub](docs/PUBLISH.es.md) · [Presentación técnica](docs/PORTFOLIO.es.md)

## Transparencia y publicación

Código en evolución; inventario, ventas, facturación y reportes están **planificados**. Angular cuenta con una fase administrativa implementada y validada localmente. Los secretos y conexiones privadas **no** deben publicarse. El script `scripts/COMPROBAR_PUBLICACION.ps1` inspecciona archivos habituales de riesgo antes del primer `git push`, pero ninguna búsqueda automática reemplaza una revisión humana de todo el código, imágenes, historial y autoría. No se publican bases con datos reales.

## Calidad y pruebas SQL

[Estado de auditoría](docs/AUDIT-STATUS.es.md) · [Diagnóstico de índices y pruebas aisladas](docs/DATABASE-VALIDATION.es.md) · [Plan SignalR](docs/REALTIME-PLAN.es.md). La ejecución local incluyó pruebas SQL aisladas y cotejo de auditoría; no constituye certificación de producción.

## Actualización: paginación, índices y SignalR

Los listados de Personas, Empresas, Cobros por cliente, Organizaciones y Auditoría admiten paginación (`pagina=1`, `tamanoPagina=20`, máximo 100). Las operaciones exitosas de creación/edición en Personas, Empresas y Cobros, así como pagos y abonos, notifican mediante `/hubs/tenant` en Clientes/Cobros. Las conexiones requieren JWT, contexto de organización y permisos; cada destinatario se revalida antes del aviso. El frontend Angular incluye administración de organizaciones; los módulos comerciales continúan en desarrollo. [Guía técnica de paginación y tiempo real](docs/PAGINACION_Y_REALTIME.es.md).

Se incluyen migraciones para índices de listados y auditoría, health checks de SQL/dependencias, comprobaciones HTTPS y manejo uniforme del error SMTP. **Esta versión requiere compilar y probar contra una instancia SQL Server local antes de publicar**; la existencia de código de pruebas no equivale a su ejecución.


## Transporte seguro de sesión y validación
Consulta [seguridad y criterios de aceptación](docs/HARDENING.es.md). El refresh JSON solo está disponible para clientes de desarrollo sin contexto de navegador; Angular usa cookie HttpOnly.

## Frontend administrativo y resultados

Angular 22.3, Angular Material, Signals y Vitest. Login, MFA, organizaciones, usuarios, roles, permisos, membresías, operaciones masivas, sesiones, perfil, auditoría y selector Estado corporativo. Para iniciar desde la carpeta `frontend`, usar Node compatible con `package.json`, `npm.cmd ci` en una instalación limpia y `npm.cmd start`; abrir `http://localhost:4200`. Las API deben estar iniciadas y el proxy local configurado. No reinstalar dependencias en una copia validada sin motivo.


Para instalaciones existentes, consulta [actualización de secretos MFA](docs/SECURITY-HARDENING.es.md) y [recuperación idempotente](frontend/docs/REFRESH_RELOAD.md).

## Estado de Fase 3

La administración modular, estructura empresarial, asignaciones, cuentas/espacio personal, aprobaciones de dos etapas y conciliación/Outbox de pagos están implementados. No hay publicador Outbox ni RabbitMQ; interfaces comerciales y finanzas personales pendientes. El 27/11 se aprobaron 260 pruebas xUnit no SQL y 104 Vitest, compilaciones y formato, y se verificaron 450 fuentes coincidentes tras el traslado a validación. La configuración permanente Prettier está confirmada. Ver [funcionalidades](docs/FEATURES.es.md), [frontend](docs/FRONTEND.es.md) y [pruebas](docs/TESTING.es.md). Integración PR #10, original y auditoría local completados; quedan evidencias y controles de producción indicados en TESTING.


[Project structure](docs/PROJECT-STRUCTURE.es.md) · [Setup](docs/SETUP.es.md) · [Backup and recovery](docs/BACKUP-RECOVERY.es.md) · [Postman index](postman/TESTING-GUIDE.es.md)
