# Roadmap de Orqelith

[English](ROADMAP.md) · [Funcionalidades](FEATURES.es.md)

| Etapa | Estado | Alcance |
|---|---|---|
| Base backend | Implementada | Identidad, Clientes, Cobros y pagos |
| Fase 3 administrativa | Desarrollo y diseño aprobados localmente | Multiempresa, permisos, módulos, estructura, cuentas/espacio personal y aprobaciones |
| Cierre de Fase 3 | En curso | Formato y traslado a validación confirmados; documentación, auditoría final, respaldo, traslado al original, regresión focalizada, PR y CI pendientes |
| Interfaces comerciales | Planificadas | Clientes, Cobros y Pagos sobre contratos existentes |
| Operación comercial | Planificada | Ventas, CRM, compras, proveedores, inventario y logística |
| Finanzas | Planificada | Finanzas personales, cuentas por pagar, gastos, reportes y facturación electrónica |
| Integración asíncrona | Aplazada | Publicador Outbox, RabbitMQ, reintentos y observabilidad de entrega |

No hay fechas comprometidas. No iniciar otra fase hasta cerrar la actual. Definir aislamiento, permisos, concurrencia, reglas de negocio y pruebas antes de ampliar módulos. Facturación requiere especificar y verificar requisitos legales; no se afirma cumplimiento DIAN. Conservar contratos existentes y migraciones incrementales.
