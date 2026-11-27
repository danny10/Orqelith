# Funcionalidades y límites actuales

[English](FEATURES.md) · [Roadmap](ROADMAP.es.md)

| Área | Implementado | Límite |
|---|---|---|
| Identidad y seguridad | Alta administrativa, login, Identity, JWT, refresh, MFA, revocación, roles y políticas | Registro público cerrado; no SSO ni certificación productiva |
| Organización | Perfiles, membresías, administración global/empresa, contexto, suspensión y auditoría | Aislamiento por tenant obligatorio |
| Módulos | Catálogo, capacidades autorizadas, pausa/reanudación de nuevas altas | Pausar altas no bloquea operaciones existentes autorizadas |
| Estructura | Sucursales, departamentos, centros de costos y asignación de usuarios | Asignación no concede permisos de negocio |
| Personal | Cuentas individuales, espacio privado independiente | Finanzas personales aún planificadas |
| Aprobaciones | Reglas, solicitudes, hasta dos etapas, reasignación, cancelación y reemisión vinculada | No ejecutan compras ni pagos; evidencia manual 110–112 pendiente |
| Clientes | Personas naturales/jurídicas, consulta y mantenimiento aislado | Backend disponible; interfaz comercial pendiente |
| Cobros y pagos | Cobros, saldos, pagos totales, abonos, permisos granulares, idempotencia, conciliación | Backend disponible; no pasarela ni interfaz comercial |
| Eventos | SignalR de cambios; Outbox transaccional de pagos | Sin publicador Outbox ni RabbitMQ |
| Frontend | Administración Angular y estándar Emerald | No ERP comercial completo |
| Operación | EF Core, health checks, Serilog, Swagger Development, xUnit, Vitest, SMTP configurable | Correo real y despliegue productivo sin certificación |

La API es fuente de verdad. Ver [evidencia de pruebas](TESTING.es.md).


## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](PROJECT-STRUCTURE.es.md) · [Postman](POSTMAN.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

Correo real pendiente; no exigir SMTP. Prevalece la guía de instalación y activación administrativa. PR #10 integrado; nueva revisión de Postman pendiente de ejecución.
