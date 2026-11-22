# Roadmap de Orqelith

[English](ROADMAP.md)

El propósito es evolucionar un **backend funcional de portafolio** hacia una plataforma modular usable, sin presentar capacidades futuras como implementadas.

## Estado presente — backend

**Implementado:** Auth/Identity, JWT+refresh, MFA, sesiones, organizaciones/permisos, clientes naturales/empresas, cobros/abonos/pagos/saldos, paginación y listados POST+JSON, SignalR por organización con revocación y pruebas manuales de flujo.

**Cierre de publicación:** regresiones 401/403/aislamiento POST, auditoría CORS/TLS/logs/secretos, NuGet, instalación desde clon y verificación final del ZIP limpio (no afirma producción certificada).

## Etapa siguiente — GitHub y revisión

1. Repositorio limpio con documentación técnica ES/EN, entorno de ejemplo, Postman y HTML SignalR.
2. Publicar repositorio y demostrar flujo completo en un equipo limpio.
3. Usarlo como portafolio para postulación a Alignerr y roles de ingeniería; actualizar mediante pull requests demostrables.

## Etapa web — Angular

SPA **Angular** posterior a GitHub (versión actual estable al implementarse; Angular 22 se había contemplado), responsive, componentes/servicios reutilizables, rutas protegidas, guards, interceptors HTTP, estados de carga y manejo consistente de errores. Pantallas: login/MFA, elección de organización, usuarios/roles/permisos, clientes personas/empresas, cobros, pagos, abonos, saldos e historial. Listados consumen **POST+JSON** con filtros, orden, búsqueda y paginación; SignalR usa contexto JWT, reconexión controlada y reconsulta de REST tras eventos. Desarrollo por PRs pequeños sin reescribir la API funcional. [Especificación](FRONTEND.es.md).

## Ampliaciones posteriores (sin fecha comprometida)

- **Comercial:** productos, inventario, compras, ventas, cotizaciones y facturación.
- **Administración:** reportes, auditoría ampliada, correos reales verificables, dashboards, tareas de fondo y notificaciones.
- **Salud (módulo separado):** agendas y citas médicas, historias clínicas, autorizaciones granulares y requisitos regulatorios a analizar antes de datos sensibles.
- **Apps:** aplicación móvil híbrida que reutilice APIs y permisos.
- **Infraestructura:** contenedores/CI/CD, despliegue en nube, outbox para eventos, observabilidad, pruebas de carga, disponibilidad y backups.

**Prioridad:** mostrar calidad y evolución incremental; ni Angular ni los módulos futuros bloquean publicar el backend.
