# Cierre técnico — endurecimiento de Fase 4

Fecha: 27/11/2026. Registro anterior a la integración final; no es certificación de producción.

## Alcance y línea base

Base oficial inicial `e136197` (PR #10 y #11). Rama `fase4/endurecimiento-preproduccion`. Los seis hallazgos autorizados fueron implementados en commits independientes; los cambios de formato del 005 se incorporaron al mismo hallazgo. Los hallazgos 002 (concurrencia de clientes), 003 (sesión), 008 (CI SQL obligatorio), 010 (índices) y 011 (resumen entre servicios) quedaron fuera. 002 se tratará por separado. No se han iniciado las interfaces comerciales.

| Hallazgo | Commit | Alcance |
|---|---|---|
| ORQ-AUD-004 | `5ecf250` | Longitud de nombre en Cobro: 241; migración ampliativa |
| ORQ-AUD-001 | `ea440ea` | Normalización UUID; sin cambios de datos |
| ORQ-AUD-005 | `32ceb5c` | Timeout HTTP completo; sustituye 2fb0210 por formato |
| ORQ-AUD-006 | `6ff3b9f` | Errores HTTP obsoletos; 12 pruebas Angular |
| ORQ-AUD-007 | `af3a497` | Pruebas comerciales con migraciones reales |
| ORQ-AUD-009 | `62e08ff` | Cancelación solo en consultas de lectura; middleware |

## Evidencia y límites

- Capturas de GitHub: Backend CI #42, Frontend CI #34 y Security #34 exitosos para `62e08ff`; los tres workflows del resto de commits también fueron exitosos en sus versiones definitivas. SQL en CI permanece opcional; no se acredita CodeQL ejecutado por el resumen de workflows.
- Confirmación del responsable del proyecto: compilaciones, pruebas xUnit, Vitest, SQL aislado, formato/lint y Gitleaks sin fallos reportados al cerrar cada entrega. 287/287 xUnit sin SQL observadas en 006; 308 xUnit sin SQL y 116 Vitest son las cantidades esperadas al cierre del 009, no un conteo final capturado. No sumar ejecuciones repetidas ni afirmar un total SQL no documentado.
- Base original de Cobros: migración `20261127140000_AmpliarNombreClienteCobro` observada, ocho migraciones y `NOMBRE_CLIENTE nvarchar(241) NOT NULL`. Total esperado de los tres servicios: 31 (17/6/8), sin nuevas migraciones en los otros cinco hallazgos.
- Diagnóstico previo a 001: 6 claves canónicas en IdempotencyRecord, 4 en Pago, cero no canónicas, vacías, duplicadas o por revisar; dos registros sin organización por tabla conservados. No se autorizó modificar datos históricos. Revisar los datos de cualquier otra base antes de aplicar el cambio.
- Verificaciones SHA-256 por entrega, respectivamente: 42/42, 24/24, 9/9, 9/9, 24/24 y 87/87. Son verificaciones repetidas de archivos autorizados en tres proyectos, no archivos únicos. Reconstrucción estática de los paquetes: 65 entradas, 51 rutas únicas (43 modificadas y 8 nuevas), hashes encadenados; no equivale a verificar el árbol completo del equipo o el commit remoto.
- Respaldos de archivos y respaldos SQL previos a 004 confirmados por el responsable. RESTORE VERIFYONLY no equivale a restauración de prueba. Preservar configuraciones privadas, secretos, datos y almacén MFA.
- Gitleaks sin hallazgos reportados en referencias accesibles y árbol de publicación; repetir antes del merge y de compartir acceso. No garantiza ausencia absoluta de secretos ni cubre referencias remotas inaccesibles. Rotar credenciales reales detectadas y limitar permisos.

## Pendientes y condiciones de entrega

Integrar por PR tras verificar la rama y la documentación; verificar CI en main, exportar el commit integrado y comprobar los tres proyectos. No cambiar workflows, índices ni contratos HTTP ajenos al alcance. La colección principal mantiene 197 solicitudes; revisión estática y guía actualizada, ejecución completa pendiente. Véase [guía Postman](../postman/TESTING-GUIDE.es.md). Pendientes históricos: casos manuales 110–112 sin evidencia específica, instalación limpia aislada, restauración de prueba, revisión de dependencias/CodeQL, verificación de CORS/HTTPS/headers/proxy/rate limit y seguridad efectiva de producción. SMTP operativo y publicador Outbox/RabbitMQ siguen pendientes. Medir antes de añadir índices. La Fase 4 comercial debe respetar precisión monetaria, concurrencia y contratos existentes.
