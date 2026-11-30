# TRAMAVIREL — Plataforma de gestión empresarial multiempresa

![TRAMAVIREL — Enterprise Platform](docs/assets/tramavirel-logo.png)

**Español** · [English](README.md) · [Licencia](LICENSE) · [Seguridad](SECURITY.md) · [Contribuciones](CONTRIBUTING.md)

TRAMAVIREL integra la administración de identidades, organizaciones, clientes, cobros, pagos y saldos mediante una arquitectura modular, con frontend administrativo y diseño corporativo Emerald.

## Inicio rápido

Sigue la [guía de instalación en Windows](docs/SETUP.es.md) para descargar el código desde GitHub, instalar los programas, crear las bases de datos, configurar el primer Administrador Global e iniciar las tres APIs y Angular. No necesitas Visual Studio, Docker ni SMTP.

## Capacidades

- Usuarios, roles, permisos, organizaciones, membresías, sucursales, asignaciones, aprobaciones y espacio personal.
- JWT, rotación de refresh tokens, MFA TOTP, sesiones revocables y cambio obligatorio de contraseña inicial.
- Aislamiento multiempresa, clientes naturales y jurídicos, cobros, abonos, pagos, idempotencia, saldos y trazabilidad.
- Paginación, control de concurrencia, auditoría administrativa y notificaciones SignalR en las APIs comerciales.

## Arquitectura

| Servicio | Responsabilidad | Base de datos de instalación nueva |
|---|---|---|
| Auth | Identidad, seguridad y organizaciones | TramavirelAuthDb |
| Clientes | Personas y empresas cliente | TramavirelClientesDb |
| Cobros | Cobros, pagos, abonos y saldos | TramavirelCobrosDb |
| Common | Autorización, JWT y utilidades compartidas | — |

**Tecnología:** Angular y Angular Material 22.3 · TypeScript · Node.js 26.13.1 · Vitest 4.1.12 · .NET 10 · ASP.NET Core · EF Core · SQL Server 2022 · Identity · Serilog · SignalR · xUnit · Swagger/OpenAPI · Postman.

## Pruebas y API

La [colección Postman](docs/POSTMAN.es.md) contiene 207 solicitudes en 26 carpetas, un entorno de ejemplo e instrucciones por escenario. Sigue las precondiciones y utiliza datos ficticios y bases aisladas. La [referencia de solicitudes](postman/TESTING-GUIDE.es.md) describe los resultados esperados.

Consulta [pruebas y evidencias](docs/TESTING.es.md) para reproducir las verificaciones automatizadas y funcionales y conocer los resultados por ejecución.

## Documentación

[Instalación](docs/SETUP.es.md) · [Índice](docs/INDEX.es.md) · [Arquitectura](docs/ARCHITECTURE.es.md) · [Frontend](docs/FRONTEND.es.md) · [Modelo de datos](docs/DATA-MODEL.es.md) · [API](docs/API.es.md) · [Seguridad](docs/SECURITY.es.md) · [Postman](docs/POSTMAN.es.md) · [Solución de problemas](docs/TROUBLESHOOTING.es.md) · [Roadmap](docs/ROADMAP.es.md)

## Alcance

El frontend administrativo está implementado. Las interfaces comerciales adicionales, inventario, ventas, facturación, contabilidad y nómina se describen en el roadmap. La instalación local utiliza datos de prueba; la configuración productiva y el correo real requieren preparación específica. Mantén secretos, bases con datos reales y configuraciones privadas fuera del repositorio.
