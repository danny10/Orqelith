# Roadmap de TRAMAVIREL

[English](ROADMAP.md) · [Funcionalidades](../README.es.md#capacidades)

| Etapa | Estado | Alcance |
|---|---|---|
| Base backend | Implementada | Identidad, Clientes, Cobros y pagos |
| Administración empresarial | Implementada | Multiempresa, permisos, módulos, estructura, cuentas/espacio personal y aprobaciones |
| Interfaces comerciales | Planificadas | Clientes, Cobros y Pagos sobre contratos existentes |
| Operación comercial | Planificada | Ventas, CRM, compras, proveedores, inventario y logística |
| Finanzas | Planificada | Finanzas personales, cuentas por pagar, gastos, reportes y facturación electrónica |
| Contabilidad | Planificada | Contabilidad general, libros, cierres e informes; requisitos locales por definir |
| Recursos humanos | Planificada | Talento humano, gestión de personal y nómina; requisitos legales por definir |
| Extensiones futuras | Por definir | Nuevos módulos según necesidades, manteniendo arquitectura y aislamiento |
| Integración asíncrona | Aplazada | Publicador Outbox, RabbitMQ, reintentos y observabilidad de entrega |

No hay fechas comprometidas. Definir aislamiento, permisos, concurrencia, reglas de negocio y pruebas antes de ampliar módulos. Facturación requiere especificar y verificar requisitos legales; no se afirma cumplimiento DIAN. Conservar contratos existentes y migraciones incrementales.

## Evolución de tiempo real

Las APIs de Clientes y Cobros ya publican avisos SignalR aislados. Las interfaces comerciales futuras deberán gestionar reconexión, cambios de sesión/contexto y reconsulta REST autorizada sin perder filtros. La entrega distribuida y el escalado multirréplica requieren diseño y validación; un Outbox persistente no equivale a un publicador operativo.
