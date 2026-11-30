> **Referencia vigente (29/11/2026):** [Identidad, compatibilidad y evidencia](IDENTITY.es.md). Identidad TRAMAVIREL integrada en `17d1982` según evidencia del titular; resultados anteriores de `c2a1702` (PR #23) son históricos. Instalación limpia de esta revisión candidata pendiente de ejecución.

> **Corte técnico 27/11/2026:** Fase 3 integrada en `main` (`e136197`, PR #10 y #11). Seis correcciones de endurecimiento validadas localmente y publicadas en la rama `fase4/endurecimiento-preproduccion` hasta `62e08ff`; integración final pendiente al redactar este registro. [Cierre técnico de Fase 4](ENDURECIMIENTO-FASE4.es.md). Las cifras anteriores son históricas.

# Roadmap de Tramavirel

[English](ROADMAP.md) · [Funcionalidades](FEATURES.es.md)

| Etapa | Estado | Alcance |
|---|---|---|
| Base backend | Implementada | Identidad, Clientes, Cobros y pagos |
| Fase 3 administrativa | Desarrollo y diseño aprobados localmente | Multiempresa, permisos, módulos, estructura, cuentas/espacio personal y aprobaciones |
| Cierre de Fase 3 | Integrada en main, PR #10 y #11 | e136197; instalación limpia pendiente |
| Endurecimiento preproducción | Seis correcciones integradas, evidencia histórica | 004, 001, 005, 006, 007, 009; 002 por separado |
| Interfaces comerciales | Planificadas | Clientes, Cobros y Pagos sobre contratos existentes |
| Operación comercial | Planificada | Ventas, CRM, compras, proveedores, inventario y logística |
| Finanzas | Planificada | Finanzas personales, cuentas por pagar, gastos, reportes y facturación electrónica |
| Contabilidad | Planificada | Contabilidad general, libros, cierres e informes; requisitos locales por definir |
| Recursos humanos | Planificada | Talento humano, gestión de personal y nómina; requisitos legales por definir |
| Extensiones futuras | Por definir | Nuevos módulos según necesidades, manteniendo arquitectura y aislamiento |
| Integración asíncrona | Aplazada | Publicador Outbox, RabbitMQ, reintentos y observabilidad de entrega |

No hay fechas comprometidas. No iniciar otra fase hasta cerrar la actual. Definir aislamiento, permisos, concurrencia, reglas de negocio y pruebas antes de ampliar módulos. Facturación requiere especificar y verificar requisitos legales; no se afirma cumplimiento DIAN. Conservar contratos existentes y migraciones incrementales.
