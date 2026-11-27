# Guía de Postman — instalación nueva y pruebas

[English](POSTMAN.md) · [Index](INDEX.es.md) · [Setup](SETUP.es.md) · [Request index](../postman/TESTING-GUIDE.es.md)

## 1. Antes de importar

Completa la guía de instalación desde cero: variables SQL, migraciones, bootstrap offline del primer Global y arranque de APIs. **No usar las bases originales ni un servidor productivo.** La colección contiene 197 solicitudes; no es un Runner integral. No se ejecutaron las nuevas solicitudes en esta revisión. Se conservan los casos anteriores y se incorporan rutas de Fase 3; los escenarios antiguos avanzados requieren revisión y preparación adicional antes de cada envío.

1. En Postman Desktop pulsa Import y selecciona `postman/Orqelith.postman_collection.json` y `postman/Orqelith.postman_environment.example.json`. Selecciona el entorno importado. No reemplaces tu entorno privado de trabajo.
2. En Environments, usa los valores locales, no compartidos. Define `confirmarValidacion` = `BD_AISLADA_VERIFICADA` exclusivamente tras comprobar los tres destinos SQL aislados. La barrera de colección limita localhost:5101–5103; **no verifica físicamente SQL**. Nunca Run all. Desactiva cookie jar en pruebas Bearer normales o limpia las cookies locales antes de iniciar; usa el transporte cookie exclusivamente en su carpeta específica.
3. En la colección selecciona la petición, revisa Authorization, Params y Body, pulsa Send y luego Test Results. El índice enumera todas las rutas, método, variables y aserciones. Si una variable no está resuelta, detente y revisa su origen. Los tests capturan identificadores y tokens; verifica la respuesta antes de continuar. No inventes GUID de recursos. 401/403/404/409/429 pueden ser resultados esperados según el caso.

## 2. Variables iniciales

- `adminEmail`, `adminPassword`: credenciales propias elegidas en el bootstrap. No hay credenciales por defecto. `adminCodigoMfa`: código TOTP vigente después de activar MFA; no es el secreto.
- `organizacionNombre`, `organizacionNIT`, `organizacionBNIT`: nombres e identificaciones ficticias únicas para A/B. `adminEmpresaEmail`, `adminEmpresaPassword`, `adminEmpresaDocumento`; equivalentes B `adminEmpresaBEmail`, `adminEmpresaBPassword`, `adminEmpresaBDocumento`; `demoUserEmail`, `demoUserPassword`, `demoUserDocumento`: cuentas nuevas distintas, identificaciones ficticias únicas. Contraseñas fuertes de al menos 12 caracteres y cuatro distintos, mayúscula, minúscula, dígito, símbolo; no reutilizar. `adminEmpresaNewPassword`, `demoUserNewPassword`: claves distintas de las iniciales. `adminEmpresaCodigoMfa`: código de su propio autenticador.
- `personalEmail`, `personalPassword`, `personalNewPassword`, `personalDocumento`: cuenta personal nueva, diferente de las empresariales. `runSuffix`: código alfanumérico corto único por ejecución. `fechaVencimiento`: fecha futura según el contrato. `recoveryNewPassword`: valor ficticio fuerte para la prueba negativa, no una clave real.
- `authUrl`, `clientesUrl`, `cobrosUrl`: localhost 5101, 5102, 5103. Tokens, IDs y versiones: dejar vacíos inicialmente. `globalAccessToken` se actualiza al login/contexto, `accessToken` se usa para negocio, `organizacionId` sale de alta A, `contextoId` de `data.contextId`; `personaId`, `empresaId`, `cobroId` de sus altas; `sucursalId` y versiones del alta/listados; `adminEmpresaUserId`, `demoUserId` de alta administrativa; la regla captura código/versión, la solicitud usa GUID local generado y captura versión. No reutilizar versiones obsoletas salvo prueba negativa. `solicitudId`: se genera al crear; limpiar para una solicitud nueva, conservar para replay.

## 3. Orden, desde el Administrador Global

| Etapa | Instrucciones | Resultado esperado |
|---|---|---|
| 00 | Seis health/readiness | HTTP 200 cada API |
| 01.01 | Primer login Global, MFA aún no activa | 200; captura JWT y refresh |
| 01.02 | MFA setup; registrar manualmente `secret` en app TOTP | 200; no copiar al entorno |
| 01.03 | Escribir código actual en `adminCodigoMfa`, habilitar | 204, sesiones revocadas |
| 01.04–01.08 | Login con nuevo TOTP; perfil/roles/sesiones | 200; JWT vigente |
| 02 | Alta A con activación administrativa, listar, ingresar contexto, membresías/auditoría | 201 alta, 200 consultas/contexto |
| 03–04 | Crear clientes, cobrar, abonar y pagar; repetir solo pasos idempotentes previstos | 201 altas, saldo final cero, negativos esperados |
| 05 | Crear operador; login inicial Admin y Operador → cambio obligatorio → login definitivo; activar MFA propia Admin y relogin; contexto A | 201, 204, 200; cada cuenta conserva su token |
| 06 | Global A crea y modifica sucursal, lista y asigna operador; operador consulta propias | 201/200/204 |
| 07 | Global A catálogo, conciliación, pausa y reanudación; releer versión antes de cada cambio | 200/204; admisión pausada 409 |
| 08 | Global A solicita; Admin Empresa y Operador elegibles distintos aprueban en orden | 200; versión rotada por cada decisión |
| 09 | Global sale de A; crea cuenta personal, cambio obligatorio, espacio propio, desactiva/reactiva; vuelve a A | 200/201/204, sin acceso empresarial de cuenta personal |
| 10–11 | Actividad de sesión y negativas de autorización con tokens vigentes | 204 y códigos de tests |
| 12 | Crear B y sus propios clientes/cobro, comprobar aislamiento desde A | 201/200/404 |
| 13–25 | Escenarios avanzados independientes: correo deshabilitado, revocación, paginación, suspensión, cookies, regresiones | Preparar contextos y versiones primero; no ejecutar en bloque |

Los escenarios 13–25 pueden invalidar tokens, desactivar cuentas y cambiar estados. Vuelve a hacer login, seleccionar contexto y releer detalles para obtener las versiones; si `orgBToken` dejó de ser vigente, autentica una sesión separada de Global para B o repite el cambio de contexto y actualiza las variables del escenario. No uses JWT de A como B. Para caso de versión antigua, conserva `oldRowVersion` antes del cambio. En pruebas de lote lee primero el impacto y copia IDs/versiones de esa respuesta; para sesión usa `data.items` del listado (contrasta respuesta real). En pruebas browser usa su propio handle/cookies, no mezcles con refresh JSON. Los casos de seguridad de correo deshabilitado esperan rechazo; confirmación con token deliberadamente inválido devuelve 401. No crear tokens de confirmación en SQL. Los casos avanzados no se han certificado como una secuencia automática desde cero.

## 4. Cómo interpretar resultados y recuperar una prueba

Un `Test Results` verde indica que la aserción de esa petición pasó, no que todas las reglas de negocio estén cubiertas. Si falla, conserva solo código HTTP, nombre numerado, servidor/base verificados y detalle sin secretos; repara la precondición. No repitas escrituras a ciegas, especialmente pagos. Si reintentas por idempotencia, mantén misma clave y cuerpo; una nueva creación usa clave nueva. Para recuperar un escenario que revoca sesiones, login nuevo con MFA y contexto correcto. La colección no contiene credenciales ni datos originales; limpia el entorno local/cookies después y nunca lo exportes lleno. Ver [matriz de rutas](API-ROUTES.es.md), [pruebas](TESTING.es.md) y [diagnóstico](TROUBLESHOOTING.es.md).
