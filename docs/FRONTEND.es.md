# Frontend administrativo Angular

[English](FRONTEND.md) · [Índice](../README.es.md#documentación)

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
| Acción principal | `#047857` |
| Encabezados de módulos planificados | `#C5D5CE` |

- Una única franja verde por tabla: encabezado de columnas, títulos y conteos fuera del bloque. Tablas internas conservan solo la cabecera de columnas. No mostrar GUIDs ni identificadores técnicos como datos de usuario.
- Modales con título centrado, blanco, en negrita e icono coherente con la operación; contenido más claro que el fondo, sin blanco puro. Conservar cierre, validación, confirmación y acciones de riesgo.
- Tarjetas con backend disponible: título blanco sobre Emerald; planificadas: título oscuro sobre tono neutro. El color indica disponibilidad de backend, no permiso ni estado de altas.
- Reutilizar `orq-data-table`, `table-wrap`, `orq-filter-panel`, `CatalogSelectComponent`, `PaginationComponent`, `StatusPillComponent`, `page-preferences`, `foregroundRefreshEvents`, `NotificationService` y `CorporateToastComponent`. Respetar modo oscuro y diseño responsive.
- Paginación de servidor según contrato; no agregar paginación al detalle de auditoría ni a formularios de selección. Recarga silenciosa preservando filtros, foco y página, sin F5 ni renovación por polling. Los resultados transitorios usan toast corporativo; las confirmaciones siguen siendo modales. Cerrar sin ejecutar escritura ni destello de error.

## Seguridad e integración

Access token en memoria y refresh HttpOnly. Los guards son UX; las API validan sesión, tenant y permisos. Manejar 401, 403, 404, 409 y 429; no reintentar agresivamente. No introducir secretos ni HTML inseguro. Los listados comerciales y los listados/búsquedas administrativos documentados usan POST con filtros JSON; GET se conserva para las consultas de detalle y otros endpoints que así lo definen. Consulta el [inventario vigente de rutas](API-ROUTES.es.md). Las APIs de Clientes y Cobros publican notificaciones SignalR mediante `/hubs/tenant`; las pantallas administrativas Angular actualizan los listados mediante recarga silenciosa y eventos de primer plano. Los avisos SignalR no sustituyen la lectura del estado persistido.

## Desarrollo y formato

Desde `frontend`: `npm.cmd ci` solo para instalación limpia; `npm.cmd start` (4200). APIs en 5101–5103. Formato de fuente: dos espacios, `printWidth: 100`, comilla simple, coma final `all`, sensibilidad HTML `strict`, formato embebido `off`. Proteger catálogos generados y lockfile. `npm.cmd run format:check`, `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test`. La configuración de Prettier se conserva en `.prettierrc.json`; el hook pre-commit usa lint-staged y el workflow de frontend ejecuta `npm run format:check`. Comprueba la configuración del editor local y consulta los resultados vigentes de [pruebas](TESTING.es.md). Las plantillas embebidas pueden conservar líneas largas.

Ver [pruebas](TESTING.es.md) y [desarrollo](DEVELOPMENT.es.md).

## Revisión de contratos OpenAPI

Con las tres especificaciones JSON exportadas de Swagger de la versión bajo prueba (`auth.json`, `clientes.json`, `cobros.json`), ejecutar desde `frontend`:

```powershell
npm.cmd run openapi:review -- "C:\ruta\especificaciones" "C:\ruta\revision-nueva"
```

La salida debe ser un directorio inexistente fuera del repositorio. El comando contrasta los métodos y rutas de llamadas `HttpClient` de la aplicación contra las especificaciones y genera los clientes de revisión con `ng-openapi-gen` 1.1.0; conserva los DTO y servicios actualmente utilizados. `frontend-contract-report.json` identifica discrepancias; ante una discrepancia, la generación se detiene con error. No sustituye la comprobación de DTO, autorizaciones, cookies y Postman contra los servicios reales. Ejecutar con las especificaciones de la misma revisión.

En las revisiones siguientes, añade como tercer argumento la ruta de la revisión previamente aprobada. `contract-drift.json` informa cambios en rutas, componentes DTO y definiciones de seguridad; la deriva detiene la generación. Conserva los informes de revisión fuera del repositorio, revisa los cambios y aprueba explícitamente los tres JSON de referencia canónicos. La ejecución local no modifica workflows; CI también realiza este control.

## Sesión y navegación

El Administrador Global sin MFA entra en «Protege tu cuenta» antes de los módulos administrativos. El token de acceso queda en memoria; la restauración al recargar utiliza refresh HttpOnly y conserva solo identificadores no secretos en el almacenamiento del navegador. Una denegación de autorización auténtica se procesa sin confundirla con una interrupción de transporte. El cambio de contexto conserva los límites de sesión. Los guards protegen la navegación, no sustituyen la autorización del backend. Los conflictos 409 conservan borradores y selecciones no secretas para revisión sin reenvío automático.

Consulta [seguridad de sesión](SECURITY-HARDENING.es.md) y [contratos de la API](API.es.md).

### Control OpenAPI automatizado

El workflow Frontend CI ejecuta las pruebas de rutas existentes, compila los tres servicios .NET, exporta sus especificaciones Swagger reales por loopback con configuración sintética desechable y ejecuta `openapi:review` con una referencia. No utiliza las bases de trabajo, claves productivas ni SMTP. Cada host se detiene tras exportar. Cuando existe la referencia versionada, CI utiliza obligatoriamente los tres archivos aprobados `frontend/tools/openapi/baseline/{auth,clientes,cobros}.json`. Una ruta faltante, un fallo de generación, una referencia incompleta o un cambio de esquema hacen fallar el control; los cambios intencionales exigen revisar las especificaciones generadas en `current/` y aprobar explícitamente los tres archivos de referencia. CI no reescribe la referencia, DTOs ni el historial de GitHub. Solo sube especificaciones e informes/clientes de revisión; excluye registros privados de ejecución y claves sintéticas. El control detecta cambios de esquemas OpenAPI, no demuestra equivalencia semántica completa de DTOs manuales; mantener pruebas reales de Postman y DTOs. Si no existe ninguna referencia versionada, el script usa la base del PR o el commit anterior al push (primer padre si no se proporciona base válida). Una referencia parcial se rechaza. Los resultados de CI por commit se registran en [pruebas](TESTING.es.md).
