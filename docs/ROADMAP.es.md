> **Estado vigente (25/11/2026):** [Aceptación técnica y checklist de producción](ACCEPTANCE-2026-11-25.es.md). 225/225 pruebas automatizadas, cero fallidas u omitidas; auditorías NuGet/npm previas sin vulnerabilidades detectadas (antes del ajuste refresh). Este corte sustituye cifras y pendientes históricos contradictorios.

# Roadmap de Orqelith — evolución prevista

[English](ROADMAP.md) · [README principal](../README.es.md) · [Especificación técnica](TECHNICAL-SPECIFICATION.es.md)

Este roadmap expresa **funcionalidades proyectadas**, no compromisos de fecha ni características ya disponibles. La implementación depende del diseño y de las prioridades del producto. El objetivo es evolucionar del backend actual a una plataforma empresarial web.

| Etapa | Estado | Alcance |
| --- | --- | --- |
| **Base backend** | **Implementada en el código revisado** | Auth, usuarios/roles, personas, empresas, cobros, pagos/abonos, saldos, historial, seguridad básica, Swagger, Postman y xUnit. |
| **Preparación pública** | **Validación local aprobada; actualización del repositorio pendiente** | README bilingües, documentación técnica, CI sin SQL, configuración Docker opcional y revisión de secretos. |
| **Operación comercial** | **Planeada** | Productos y servicios, proveedores, cotizaciones, ventas, compras e inventario. |
| **Administración financiera** | **Planeada** | Gastos, cuentas por pagar, cartera, reportes, dashboards y facturación electrónica colombiana, con requisitos fiscales por definir. |
| **Escala organizacional** | **Base implementada y validada** | Organizaciones, membresías y permisos granulares implementados. Sedes/sucursales y ampliación de auditoría: planeadas. |
| **Experiencia e integraciones** | **Parcialmente implementada** | Angular administrativo validado; interfaces comerciales, notificaciones y recordatorios futuros. |
| **Extensiones opcionales** | **Visión a evaluar** | CRM, portal de clientes, pasarelas de pago, automatización e IA. |

## Criterios para abordar nuevas etapas

1. Conservar el backend existente; añadir módulos y migraciones incrementales.
2. **Diseñar aislamiento de datos y permisos por organización antes de permitir uso multiempresa real.** El parche añade aislamiento por organización, roles y permisos. Aislamiento probado localmente; conciliar datos legados y validar infraestructura antes de ofrecer servicio real.
3. Para ventas e inventario, definir reglas de existencias, devoluciones, concurrencia y trazabilidad antes de conectar movimientos financieros.
4. Para facturación electrónica colombiana, implementar solo tras especificar los requisitos legales/DIAN y sus integraciones; no afirmar cumplimiento regulatorio por adelantado.
5. Construir frontend Angular sobre contratos de API documentados y autorización apropiada, sin exponer secretos JWT ni conexiones de bases de datos.
6. Incorporar nuevas pruebas para cada regla de negocio y mantener separadas las pruebas SQL aisladas.

Las funcionalidades aquí planeadas **no deben presentarse en GitHub como terminadas**. El README enumera el roadmap brevemente; este documento explica el orden y sus dependencias sin asignar fechas artificiales.
