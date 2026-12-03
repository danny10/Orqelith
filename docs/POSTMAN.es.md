# Guía de Postman — instalación nueva y pruebas

[English](POSTMAN.md) · [Index](../README.es.md#documentación) · [Setup](SETUP.es.md) · [Request index](../postman/TESTING-GUIDE.es.md)

## 1. Antes de importar

Completa la [instalación](SETUP.es.md), crea el primer Administrador Global y arranca las APIs. Usa exclusivamente bases de pruebas aisladas de TRAMAVIREL. La colección contiene 115 solicitudes en 22 carpetas para verificar los contratos de las APIs, autenticación, autorización, aislamiento multiempresa, operaciones financieras, concurrencia y manejo de errores. La ejecución manual confirmó las 112 solicitudes aplicables; 3 de configuración inicial MFA no aplicaban. El entorno de ejemplo contiene 105 variables ordenadas alfabéticamente. Ejecuta cada escenario según sus precondiciones y orden, no mediante Run all.

1. En Postman Desktop pulsa Import y selecciona `postman/Orqelith.postman_collection.json` y `postman/Orqelith.postman_environment.example.json`. Selecciona el entorno importado. No reemplaces tu entorno privado de trabajo.
2. En Environments, usa los valores locales, no compartidos. Define `confirmarValidacion` = `BD_AISLADA_VERIFICADA` exclusivamente tras comprobar los tres destinos SQL aislados. La barrera de colección limita localhost:5101–5103; **no verifica físicamente SQL**. Nunca Run all. Desactiva cookie jar en pruebas Bearer normales o limpia las cookies locales antes de iniciar; usa el transporte cookie exclusivamente en su carpeta específica.
3. En la colección selecciona la petición, revisa Authorization, Params y Body, pulsa Send y luego Test Results. El índice enumera todas las rutas, método, variables y aserciones. Si una variable no está resuelta, detente y revisa su origen. Los tests capturan identificadores y tokens; verifica la respuesta antes de continuar. No inventes GUID de recursos. 401/403/404/409/429 pueden ser resultados esperados según el caso.

## 2. Variables iniciales

- `adminEmail`, `adminPassword`: credenciales propias elegidas en el bootstrap. No hay credenciales por defecto. `adminCodigoMfa`: código TOTP vigente después de activar MFA; no es el secreto.
- `organizacionNombre`, `organizacionNIT`, `organizacionBNIT`: nombres e identificaciones ficticias únicas para A/B. `adminEmpresaEmail`, `adminEmpresaPassword`, `adminEmpresaDocumento`; equivalentes B `adminEmpresaBEmail`, `adminEmpresaBPassword`, `adminEmpresaBDocumento`; `demoUserEmail`, `demoUserPassword`, `demoUserDocumento`: cuentas nuevas distintas, identificaciones ficticias únicas. Contraseñas fuertes de al menos 12 caracteres y cuatro distintos, mayúscula, minúscula, dígito, símbolo; no reutilizar. `adminEmpresaNewPassword`, `demoUserNewPassword`: claves distintas de las iniciales. `adminEmpresaCodigoMfa`: código de su propio autenticador.
- `personalEmail`, `personalPassword`, `personalNewPassword`, `personalDocumento`: cuenta personal nueva, diferente de las empresariales. `runSuffix`: código alfanumérico corto único por ejecución. `fechaVencimiento`: fecha futura según el contrato.
- `authUrl`, `clientesUrl`, `cobrosUrl`: localhost 5101, 5102, 5103. Tokens, IDs y versiones: dejar vacíos inicialmente. `globalAccessToken` se actualiza al login/contexto, `accessToken` se usa para negocio, `organizacionId` sale de alta A, `contextoId` de `data.contextId`; `personaId`, `empresaId`, `cobroId` de sus altas; `sucursalId` y versiones del alta/listados; `adminEmpresaUserId`, `demoUserId` de alta administrativa; la regla captura código/versión, la solicitud usa GUID local generado y captura versión. No reutilizar versiones obsoletas salvo prueba negativa. `solicitudId`: se genera al crear; limpiar para una solicitud nueva, conservar para replay.

## 3. Orden de escenarios (no Run all)

| Grupo | Preparación y ejecución |
|---|---|
| 00–02 | Readiness de los tres servicios. Global: 01.01–01.04 solo si necesita activar MFA; con MFA activa usar 01.04. 01.08 lista sesiones. Crear A con 02.01 y entrar con 02.03. |
| 03–04 | Altas de Persona y Empresa capturan versiones; ejecutar las solicitudes del índice en su orden. 03.01a requiere la migración de identidad documental canónica. Las lecturas posteriores verifican versiones, saldo y datos persistidos. El replay de pago precede a la verificación de saldo final. |
| 05–08 | Alta y cambio obligatorio de las dos cuentas empresariales; MFA Admin Empresa solo una vez; relogin y contexto de ambos. Crear sucursal nueva 06.02 y asignar una sola vez 06.05 con versión null; 06.06 confirma pertenencia. Catálogo, pausa, consulta, versión fresca y reanudación de Cobros; regla y dos decisiones de responsables distintos. |
| 09 | Global A sale con 09.01, probar 15.08 y 15.10 inmediatamente; crear cuenta personal, cambio obligatorio y login propio; crear/editar espacio y leerlo. Recuperar el contexto exacto de la solicitud siguiente solo si es necesario. |
| 11–12 | Negativas y referencia de cobro del Operador; crear B, ingresar con 12.02, crear persona B y cobro B. La creación captura documento y RowVersion. Mantener sesiones A/B válidas e independientes. |
| 15, 18, 23, 24, 25 | Detalle/edición administrativa; pruebas negativas y aislamiento de escritura, listado y búsqueda con sesiones independientes A/B vigentes. |
| 19, 17 | Prohibición de desactivar MFA Global; login, refresh y logout con cookies. Usar códigos TOTP nuevos. |
| 20 | Lotes de membresías/cuentas y edición de acceso. Releer versiones del usuario y de cada membresía antes de modificar. |
| 22 | Impacto, suspensión, revocación del Operador y reactivación de A/B. Obtener `datos.rowVersion` de cada organización mediante 15.01 y una lectura temporal sin scripts de B. |
| 13 | Al final: refresh, recuperación con correo deshabilitado y revocación de sesiones propias. Cerrar todas las sesiones solo al terminar. |

Para volver a A utiliza 02.03 con `organizacionId` real de A y token Global válido. Si ya existe MFA, no la actives otra vez. No se cuentan las repeticiones manuales de una solicitud como definiciones nuevas; una repetición necesaria (login, contexto o versión) sigue siendo una llamada HTTP. Los casos 13–25 son independientes, no un runner único. Antes de 13.07 usa 01.08 con la sesión propietaria. Antes de 22.02 asegúrate de que el Operador A tiene JWT vigente, ambas organizaciones son ficticias y activas, y las versiones son actuales; 16.02 verifica revocación antes de 22.03–22.04. Tras cada cambio comprueba resultados y restaura el estado de las bases aisladas. Correo habilitado y límites temporales requieren escenarios reales separados; un 403 del flujo deshabilitado no los acredita.

### Versiones y sesiones para los últimos escenarios

- 20.03 usa `membresiaVersion` de la membresía del Operador en A; 20.04 usa la versión de la nueva membresía en B. Para 20.06 y 20.07 relee 20.01 y copia `version` del usuario a `usuarioVersion`. En 20.09 relee la membresía de A y usa `membresiaVersion` y `permisosAnteriores` (CSV). Nunca copies versiones de otra cuenta.
- Para 22.01/22.02, `organizacionId` es A y `estadoOrgIdB` es `organizacionBId`. Usa `datos.rowVersion` de A y B en `estadoOrgVersionA` y `estadoOrgVersionB`. Para consultar B duplica temporalmente 15.01, usa `{{organizacionBId}}` en la URL y quita los scripts para no sobrescribir variables de A. 22.02 captura las nuevas versiones para 22.03/22.04. Verifica que ambas organizaciones vuelvan a estar activas.
- Antes de suspender, recupera una sesión válida del Operador mediante 05.11 y 05.12; comprueba su validez antes de 22.02. Ejecuta 16.02 sin renovar ese token. Un 401 con un JWT ya vencido no demuestra revocación.
- Para 13.07 selecciona `sesionId` de otra sesión propia vigente obtenida con 01.08; no supongas que la más antigua es necesariamente la sesión ajena al cliente actual. 13.09 debe ser la última solicitud. Si cambia el contexto o se rota el refresh, utiliza los tokens nuevos que captura la colección.

## 4. Cómo interpretar resultados y recuperar una prueba

Un `Test Results` verde indica que la aserción de esa petición pasó, no que todas las reglas de negocio estén cubiertas. Si falla, conserva solo código HTTP, nombre numerado, servidor/base verificados y detalle sin secretos; repara la precondición. No repitas escrituras a ciegas, especialmente pagos. Si reintentas por idempotencia, mantén misma clave y cuerpo; una nueva creación usa clave nueva. Para recuperar un escenario que revoca sesiones, login nuevo con MFA y contexto correcto. La colección no contiene credenciales ni datos originales; limpia el entorno local/cookies después y nunca lo exportes lleno. Ver [matriz de rutas](API-ROUTES.es.md), [pruebas](TESTING.es.md) y [diagnóstico](SETUP.es.md#9-errores-frecuentes-y-seguridad).

## Regresión de concurrencia

Tras `03.05`, ejecutar `03.05a` y `03.05c`; tras `03.08`, ejecutar `03.08b` y `03.08d`; tras `04.17`, ejecutar `04.17a` y `04.17c`. No volver a leer el recurso entre la captura de la versión anterior y el intento obsoleto. Los PATCH capturan versiones nuevas solo tras éxito; las negativas no las reemplazan. `18.04` usa la versión real vigente de Persona B (`personaBRowVersion`) para comprobar 404 por aislamiento, no 400 de validación. Ver [contrato y pruebas](API.es.md).

## Regresión de clientes, cobros y aislamiento

1. Con Global en A y cuentas sintéticas A vigentes, ejecutar grupos 03 y 04 conforme al índice. Conservar IDs y RowVersion de A. Usar 03.05c, 03.08d y 04.17c como lecturas posteriores a conflictos; 04.10/04.12 y 07.03 comprueban saldos, historial y conciliación. No repetir escrituras con nuevas claves si el resultado es incierto.
2. Crear B con 12.01, 12.02, 12.03 y 12.05; 12.03 captura `personaBId`, `personaBRowVersion` y `__auditDocumentoB`; 12.05 captura `cobroBId`. Mantén `personaId`, `empresaId` y `cobroEmpresaId` de A. Verifica que A/B sean distintas, y que el cobro B esté pendiente. Mantén JWT válidos e independientes para A y B (Global en B; Admin Empresa A). No sustituir token A por B.
3. Ejecutar 18.04 y 18.07 con Admin Empresa A: ambos deben dar 404, no 400/401/403. Usar versión B vigente y datos ficticios. Ejecutar 24.01, 24.04–24.06, 25.01–25.03: positivo y negativo de listado/búsqueda con la organización correspondiente. Si un token expira, reautenticar y recuperar el contexto exacto mediante 01.04/12.02 para Global en B, 01.04/02.03 para Global en A o 05.09/05.10 para Admin Empresa A; preservar IDs de cada fixture. SQL y Playwright complementan la regresión completa.

## Verificación de SignalR

1. Inicia las tres APIs y abre localmente [el cliente HTML de pruebas](../tools/Orqelith_SignalR_Prueba_Visual.html). Selecciona Clientes (5102) o Cobros (5103).
2. Autentica sesiones de prueba independientes: AdministradorEmpresa A (`05.09` y `05.10`), un operador A con los permisos necesarios y una cuenta autorizada en B, siguiendo el índice de solicitudes. Conecta los tres JWT vigentes sin compartirlos ni guardarlos en archivos.
3. Genera un cambio autorizado en A (por ejemplo, `04.01`); los destinatarios autorizados de A reciben `entity.changed` y B no recibe ningún aviso de A.
4. En el panel de operador, «Consultar sesión» invoca `GetMySessionId()` en el hub. Con ese `sid`, crea una solicitud temporal `DELETE {{authUrl}}/api/auth/sessions/{sid}` (sustituye `{sid}` por el identificador real de la sesión sintética), sin cuerpo y con Authorization Bearer del **Operador propietario** de la sesión; no uses `globalAccessToken`. Antes de revocar, verifica que ese JWT obtiene 204 en `GET {{authUrl}}/api/auth/session/validate`. Ejecuta DELETE y espera HTTP 204 y el cierre de la conexión; comprueba con el JWT revocado que `GET {{authUrl}}/api/auth/session/validate` devuelve 401 y que un cambio posterior no llega a esa conexión ni a B. No reconectes el operador revocado ni alteres la solicitud original 13.07 de la colección.
5. El HTML se usa solo en desarrollo local. El JWT viaja en la conexión, no debe quedar en logs ni capturas. Consulta [API](API.es.md) para el protocolo y sus límites. Un evento entre organizaciones o posterior a la revocación confirmada requiere investigación.


## Cobertura y validación

La colección de 115 solicitudes cubre escenarios HTTP representativos de Auth, Clientes y Cobros. El [índice de solicitudes](../postman/TESTING-GUIDE.es.md) contiene sus métodos, rutas y aserciones. Las pruebas SQL, xUnit, Vitest y Playwright complementan la cobertura. No se consideran aprobados los escenarios aún no ejecutados.
