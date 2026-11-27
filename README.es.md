> **Corte vigente: 27/11/2026, validación local.** 260 pruebas xUnit no SQL y 104 Vitest aprobadas; publicación, auditoría final y CI remoto pendientes. [Evidencia y límites](docs/TESTING.es.md).

> **Actualización de seguridad vigente:** [Guía de seguridad y aceptación](docs/SECURITY-HARDENING.es.md). Incluye rate limit general, CSP, recuperación de 30 min, confirmación de correo de 24 h, migración de secretos MFA, Gitleaks, CodeQL y evidencia CI. Las instrucciones anteriores que contradigan esta guía quedan sustituidas.

# Orqelith — Plataforma empresarial multiempresa

> **Actualización vigente:** [Administración de organizaciones](docs/ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

**Español** · [English](README.md)

> Proyecto personal en desarrollo. Este repositorio muestra un backend y un frontend administrativo funcionales y sus decisiones de ingeniería; no se presenta como un producto SaaS desplegado ni como una plataforma comercial terminada.

Orqelith es una plataforma de gestión para profesionales independientes y empresas. Permite administrar identidades, organizaciones, clientes naturales y jurídicos, cobros, pagos parciales o totales y saldos. La siguiente evolución contempla inventario, ventas, facturación, reportes y nuevas interfaces comerciales. La fase administrativa Angular ya está implementada y validada localmente.

## Stack y módulos

| Proyecto | Responsabilidad | Base de datos |
|---|---|---|
| `OrqelithAuth` | Usuarios, roles, MFA, sesiones, organizaciones y membresías | `OrqelithAuthDb` |
| `OrqelithClientes` | Personas y empresas cliente, filtradas por organización | `OrqelithClientesDb` |
| `OrqelithCobros` | Cobros, pagos, abonos, saldos, movimientos e idempotencia | `OrqelithCobrosDb` |
| `OrqelithCommon` | JWT, autorización, excepciones y utilidades compartidas | Sin base propia |

**Tecnología:** Angular/Material 22.3.0 · TypeScript · Vitest 4.1.12 · .NET 10 · ASP.NET Core · EF Core 10 · SQL Server · Identity · JWT/refresh rotation · TOTP MFA · Serilog · Swagger/OpenAPI · xUnit · Postman. SQL Server se ejecuta de forma local o independiente; **Docker es opcional**.

## Funcionalidades implementadas

- Alta administrativa (registro público denegado), login, confirmación/recuperación de cuentas mediante tokens de Identity; servicio de correo con perfiles **Mailpit (Development)** y **SMTP real (configurable)**. La entrega de correos aún está pendiente de verificación end-to-end.
- Autenticación JWT y rotación de refresh tokens; revocación de sesiones, logout y logout global.
- MFA verificado al inicio de la sesión; JWT 15 min, inactividad 30 min, máximo 8 h; bloqueo tras cinco fallos.
- Organizaciones y membresías; aislamiento por organización en consultas y operaciones de negocio, más trazas de auditoría.
- Clientes naturales y empresas cliente (distintos de las organizaciones que utilizan la plataforma).
- Cobros por cliente, pagos y abonos transaccionales, control de sobrepago, saldos, historial e idempotencia.

## Inicio rápido — Windows, sin Docker

**Requisitos:** .NET 10 SDK, SQL Server Developer/Express/2022 o compatible disponible localmente, PowerShell 5.1+ y Postman. Visual Studio es opcional.

1. Clona el repositorio y abre PowerShell **en la carpeta raíz**.
2. Ejecuta `powershell -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1`. Este script únicamente acepta instancias SQL locales con autenticación Windows. **Se detiene si ya existen las tres bases esperadas**, salvo que uses el modo explícito para bases existentes. Genera una clave JWT privada compartida para los tres servicios y aplica las migraciones a las bases del proyecto.
3. **Antes de iniciar las APIs**, ejecuta `powershell -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1` para crear el primer usuario de forma offline. Después inicia los servicios con `powershell -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1`.
4. Visita [Auth](http://localhost:5101/swagger), [Clientes](http://localhost:5102/swagger) y [Cobros](http://localhost:5103/swagger).
5. Activa MFA (TOTP) para el Global recién creado y sigue [la guía de Postman](docs/POSTMAN.es.md). El setup no incorpora usuarios ni contraseñas de demostración.

**Ruta manual, SQL autenticado y errores frecuentes:** [Guía completa de instalación](docs/SETUP.es.md).

## Probar con Postman

Incluye `postman/Orqelith.postman_collection.json` (**115 solicitudes, carpetas 00–14**) y `postman/Orqelith.postman_environment.example.json` (**sin secretos**). La colección guía un flujo de login → organización → contexto → clientes → cobros y pagos; además, incluye pruebas negativas de seguridad y aislamiento multiempresa. Lee [POSTMAN en español](docs/POSTMAN.es.md) antes de ejecutar pruebas que revocan sesiones.

Las pruebas manuales previamente reportadas por el autor cubrieron las carpetas 06–08 y 7 de 9 solicitudes de la carpeta 09; **las dos confirmaciones que requieren tokens recibidos por correo siguen pendientes**. Esos resultados no sustituyen una ejecución independiente por el revisor.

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

La administración modular, estructura empresarial, asignaciones, cuentas/espacio personal, aprobaciones de dos etapas y conciliación/Outbox de pagos están implementados. No hay publicador Outbox ni RabbitMQ; interfaces comerciales y finanzas personales pendientes. El 27/11 se aprobaron 260 pruebas xUnit no SQL y 104 Vitest, compilaciones y formato, y se verificaron 450 fuentes coincidentes tras el traslado a validación. La configuración permanente Prettier está confirmada. Ver [funcionalidades](docs/FEATURES.es.md), [frontend](docs/FRONTEND.es.md) y [pruebas](docs/TESTING.es.md). Publicación, auditoría final y traslado al original pendientes.
