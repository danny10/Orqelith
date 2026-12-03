# TRAMAVIREL — Plataforma de gestión empresarial multiempresa

![TRAMAVIREL — Enterprise Platform](docs/assets/tramavirel-logo.png)

**Español** · [English](README.md) · [Licencia](LICENSE) · [Seguridad](SECURITY.md) · [Contribuciones](CONTRIBUTING.md)

TRAMAVIREL integra la administración de identidades, organizaciones, clientes, cobros, pagos y saldos mediante una arquitectura modular, con frontend administrativo y diseño corporativo Emerald.

## Inicio rápido

Sigue la [guía de instalación en Windows](docs/SETUP.es.md) para descargar el código desde GitHub, instalar los programas, crear las bases de datos, configurar el primer Administrador Global e iniciar las tres APIs y Angular. No necesitas Visual Studio, Docker ni SMTP.

## Capacidades

| Área | Implementado | Límite |
|---|---|---|
| Identidad y seguridad | Alta administrativa, login, Identity, JWT, refresh, MFA inicial obligatorio para Global, revocación, roles y políticas | Registro público cerrado; sin SSO |
| Organización | Perfiles, membresías, administración global/empresa, contexto, suspensión y auditoría | Aislamiento por tenant obligatorio |
| Módulos | Catálogo, capacidades autorizadas, pausa/reanudación de nuevas altas | Pausar altas no bloquea operaciones existentes autorizadas |
| Estructura | Sucursales, departamentos, centros de costos y asignación de usuarios | Asignación no concede permisos de negocio |
| Personal | Cuentas individuales, espacio privado independiente | Finanzas personales aún planificadas |
| Aprobaciones | Reglas, solicitudes, hasta dos etapas, reasignación, cancelación y reemisión vinculada | No ejecutan compras ni pagos |
| Clientes | Personas naturales/jurídicas, consulta y mantenimiento aislado | Backend disponible; interfaz comercial pendiente |
| Cobros y pagos | Cobros, saldos, pagos totales, abonos, permisos granulares, idempotencia, conciliación | Backend disponible; no pasarela ni interfaz comercial |
| Eventos | SignalR de cambios; Outbox transaccional de pagos | Sin publicador Outbox ni RabbitMQ |
| Frontend | Administración Angular y estándar Emerald | No ERP comercial completo |
| Operación | EF Core, health checks, Serilog, Swagger Development, xUnit, Vitest, SMTP configurable | Correo real requiere configuración y verificación |

## Arquitectura

| Servicio | Responsabilidad | Base de datos de instalación nueva |
|---|---|---|
| Auth | Identidad, seguridad y organizaciones | TramavirelAuthDb |
| Clientes | Personas y empresas cliente | TramavirelClientesDb |
| Cobros | Cobros, pagos, abonos y saldos | TramavirelCobrosDb |
| Common | Autorización, JWT y utilidades compartidas | — |

**Tecnología:** Angular y Angular Material 22.3 · TypeScript · Node.js 26.13.1 · Vitest 4.1.12 · .NET 10 · ASP.NET Core · EF Core · SQL Server 2022 · Identity · Serilog · SignalR · xUnit · Swagger/OpenAPI · Postman.

La implementación aplica SOLID y separación de responsabilidades, APIs REST, DTO, transacciones y control de concurrencia. Angular utiliza Signals; las pantallas administrativas actualizan datos silenciosamente.

## Calidad y API

El proyecto cuenta con pruebas automatizadas xUnit, SQL Server, Vitest y Playwright, validación manual Postman y controles de CI. Los workflows de la revisión técnica publicada tras el PR #27 finalizaron correctamente en los jobs ejecutados; CodeQL permaneció omitido. Consulta [resultados, alcance y revisión independiente](docs/TESTING.es.md#resultados-de-validación-local).

[Guía e índice de la colección Postman](postman/TESTING-GUIDE.es.md): utiliza exclusivamente datos ficticios y bases aisladas.

## Documentación

- Instalación y operación local: [Windows](docs/SETUP.es.md) (incluye errores frecuentes), [Docker opcional](docs/DOCKER.es.md), [respaldo y recuperación](docs/BACKUP-RECOVERY.es.md).
- Referencia técnica: [Arquitectura y estructura](docs/ARCHITECTURE.es.md), [modelo de datos](docs/DATA-MODEL.es.md), [frontend](docs/FRONTEND.es.md), [API](docs/API.es.md), [inventario HTTP](docs/API-ROUTES.es.md).
- Seguridad: [autenticación, sesiones y endurecimiento](docs/SECURITY-HARDENING.es.md), [aislamiento multiempresa](docs/SECURITY-MULTITENANCY.es.md).
- Desarrollo y calidad: [desarrollo](docs/DEVELOPMENT.es.md), [pruebas](docs/TESTING.es.md), [Postman](postman/TESTING-GUIDE.es.md), [roadmap](docs/ROADMAP.es.md), [historial de cambios](CHANGELOG.md).

## Alcance

El frontend administrativo está implementado. Las interfaces comerciales adicionales, inventario, ventas, facturación, contabilidad y nómina se describen en el roadmap. La instalación local utiliza datos de prueba; la configuración productiva y el correo real requieren preparación específica. Mantén secretos, bases con datos reales y configuraciones privadas fuera del repositorio.
