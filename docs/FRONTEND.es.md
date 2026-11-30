# Frontend administrativo Angular

[English](FRONTEND.md) · [Índice](INDEX.es.md)

La fase administrativa está implementada y aprobada visualmente. Angular, Material y CLI 22.3.0; TypeScript 6.0.3 instalado, Vitest 4.1.12 y Node 26.13.1 reportado. Componentes standalone, Signals, OnPush y servicios HTTP compartidos. Consultar los contratos en [API](API.es.md).

## Alcance

Login, MFA, perfil, seguridad de cuenta, sesiones, administración de organizaciones y usuarios, membresías y permisos, auditoría, catálogo de módulos, estructura empresarial y asignaciones, cuentas y espacio personal, reglas y solicitudes de aprobación. Las interfaces comerciales de Clientes, Cobros y Pagos aún no están implementadas.

## Diseño Emerald aprobado

| Token de referencia (modo claro) | Valor |
|---|---|
| Fondo general | `#E6EFEA` |
| Superficies de tablas, tarjetas y modales | `#EEF6F2` |
| Campos | `#F3F7F5` |
| Encabezados corporativos | `#065F46` |
| Acción principal | `#059669` |
| Encabezados de módulos planificados | `#C5D5CE` |

- Una única franja verde por tabla: encabezado de columnas, títulos y conteos fuera del bloque. Tablas internas conservan solo la cabecera de columnas. No mostrar GUIDs ni identificadores técnicos como datos de usuario.
- Modales con título centrado, blanco, en negrita e icono coherente con la operación; contenido más claro que el fondo, sin blanco puro. Conservar cierre, validación, confirmación y acciones de riesgo.
- Tarjetas con backend disponible: título blanco sobre Emerald; planificadas: título oscuro sobre tono neutro. El color indica disponibilidad de backend, no permiso ni estado de altas.
- Reutilizar `orq-data-table`, `table-wrap`, `orq-filter-panel`, `CatalogSelectComponent`, `PaginationComponent`, `StatusPillComponent`, `page-preferences`, `foregroundRefreshEvents`, `NotificationService` y `CorporateToastComponent`. Respetar modo oscuro y diseño responsive.
- Paginación de servidor según contrato; no agregar paginación al detalle de auditoría ni a formularios de selección. Recarga silenciosa preservando filtros, foco y página, sin F5 ni renovación por polling. Los resultados transitorios usan toast corporativo; las confirmaciones siguen siendo modales. Cerrar sin ejecutar escritura ni destello de error.

## Seguridad e integración

Access token en memoria y refresh HttpOnly. Los guards son UX; las API validan sesión, tenant y permisos. Manejar 401, 403, 404, 409 y 429; no reintentar agresivamente. No introducir secretos ni HTML inseguro. Los listados comerciales usan POST JSON; los administrativos nuevos pueden usar GET con parámetros según contrato. Las APIs de Clientes y Cobros publican notificaciones SignalR mediante `/hubs/tenant`; las pantallas administrativas Angular actualizan los listados mediante recarga silenciosa y eventos de primer plano. Los avisos SignalR no sustituyen la lectura del estado persistido.

## Desarrollo y formato

Desde `frontend`: `npm.cmd ci` solo para instalación limpia; `npm.cmd start` (4200). APIs en 5101–5103. Formato de fuente: dos espacios, `printWidth: 100`, comilla simple, coma final `all`, sensibilidad HTML `strict`, formato embebido `off`. Proteger catálogos generados y lockfile. `npm.cmd run format:check`, `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test`. Configuración permanente de Prettier confirmada localmente el 27/11; hooks y control de formato CI presentes; comprobar configuración de editor local. Las plantillas embebidas pueden conservar líneas largas.

Ver [pruebas](TESTING.es.md) y [desarrollo](DEVELOPMENT.es.md).
