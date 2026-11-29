> **Estado vigente E1-R9 / E6 (29/11/2026):** 12/12 bloques y 40/40 solicitudes P01–P03 aprobados; 551/551 pruebas automatizadas no SQL. Consulte [acta y pendientes](VALIDACION-E1-R9.es.md). Formato C# y Gitleaks del código limpio E5 aprobados; original actualizado, 34/34 migraciones y arranque local confirmado. Las cifras anteriores son históricas. CI remoto, historial Git, CodeQL, pruebas SQL aisladas, instalación limpia y producción pendientes.

# Guía de Postman — instalación nueva y pruebas

[English](POSTMAN.md) · [Index](INDEX.es.md) · [Setup](SETUP.es.md) · [Request index](../postman/TESTING-GUIDE.es.md)

## 1. Antes de importar

Completa la guía de instalación desde cero: variables SQL, migraciones, bootstrap offline del primer Global y arranque de APIs. **No usar las bases originales ni un servidor productivo.** La colección contiene 207 solicitudes; no es un Runner integral. Se aprobaron las 40 solicitudes P01–P03; las demás no se acreditan en esta campaña. Se conservan los casos anteriores y se incorporan rutas de Fase 3; los escenarios antiguos avanzados requieren revisión y preparación adicional antes de cada envío.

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

## Regresión de concurrencia E1-P1

Tras `03.05`, ejecutar `03.05a–c`; tras `03.08`, ejecutar `03.08a–d`; tras `04.17`, ejecutar `04.17a–c`. No volver a leer el recurso entre la captura de la versión anterior y el intento obsoleto. Los PUT capturan versiones nuevas solo tras éxito; las negativas no las reemplazan. `18.04` usa la versión real vigente de Persona B (`personaBRowVersion`) para comprobar 404 por aislamiento, no 400 de validación. Ver [contrato y pruebas](CONCURRENCY-COMMERCIAL.es.md).


## Validación E1-R9 con cuentas y bases existentes (P01–P03)

Esta sección documenta la campaña ya aprobada, no ordena repetirla. Para una futura ejecución autorizada, usa exclusivamente las tres bases aisladas verificadas, cuentas existentes y datos comerciales ficticios. No uses Runner completo. No crees bases ni administradores para reproducir el cierre. La instalación nueva descrita arriba es un flujo diferente.

1. Con Global autenticado mediante 01.04, verifica el destino B y entra con 02.03. Confirma que las altas de Clientes/Cobros permiten el escenario; si están pausadas, registra el estado y solo reanuda temporalmente con autorización y motivo. Un 409 de admisión no es un conflicto de RowVersion. Restaura la configuración al finalizar.
2. P01: ejecuta 03.01–03.08d, incluyendo las letras, en orden. P02: 04.01–04.18, incluyendo 04.17a–c. Revisa HTTP y Test Results; no reejecutes escrituras ni regeneres claves de idempotencia. Si expira el contexto Global, 13.02 rota el refresh del contexto actual; si falla, 01.04 y 02.03 con B. Conserva los IDs y las versiones. El inventario exacto está en [Acta E1-R9](VALIDACION-E1-R9.es.md).
3. P03: conserva las referencias de B ANTES de cambiar `organizacionId` a A. Copia localmente `organizacionId` a `organizacionBId`, `personaId` a `personaBId`, `empresaId` a `empresaBId`, `cobroEmpresaId` a `cobroBId` y la versión actual de la persona B a `personaBRowVersion` (Base64 de 8 bytes, sin comillas). Usa la respuesta 03.05c o una lectura autorizada vigente. Registra el saldo y RowVersion de 04.18. `orgBToken` no es necesario en las cuatro solicitudes; no copies tokens vencidos. Confirma que A y B sean distintas y activas.
4. En Global (01.04 si es necesario), establece `organizacionId` a A y usa 15.03 para identificar un AdministradorEmpresa activo existente y autorizado. `adminEmpresaEmail`: su correo; `adminEmpresaNewPassword`: contraseña actual si ya completó el cambio inicial; `adminEmpresaCodigoMfa`: TOTP vigente. 05.09 autentica y 05.10 establece A y actualiza `adminEmpresaToken`. Verifica organización, rol y permisos efectivos de clientes, cobros y pagos. Si 403 indica cambio inicial pendiente, no eludas la restricción: solo con autorización del titular/administrador competente completa el flujo 05.02 (contraseña actual en `adminEmpresaPassword`, si MFA ya está activo, sustituye `"codigoMfa": null` en 05.02 por `"codigoMfa": "{{adminEmpresaCodigoMfa}}"` localmente), 05.03 (nueva contraseña en `adminEmpresaNewPassword`), 05.06 y, únicamente si MFA no está activo, 05.07–05.08; luego 05.09–05.10. No reconfigures MFA existente ni cambies políticas. Si no hay cuenta elegible, detente.
5. Ejecuta 18.04–18.07 con `adminEmpresaToken` de A. 18.04 usa `{{personaBRowVersion}}` real. Los cuatro deben devolver 404 y 1/1 tests. No aceptar 401/403/400 como evidencia de aislamiento. 18.07 usa un cobro de prueba pendiente de B. No uses datos reales ni ejecutes 18.01–03 u otros escenarios no autorizados.
6. Vuelve con Global a B (01.04 y 02.03 con `organizacionId=organizacionBId`, copiando el valor real). Consulta 03.05c y 04.18; compara los valores y versiones originales. En el escenario aprobado: nombre y teléfono de la persona de prueba sin cambios, cobro empresarial pendiente COP 950000 sin cambio de versión; cobro individual pagado con saldo cero y dos movimientos (200000 y 300000). Estas cantidades son datos ficticios del escenario, no valores a cargar en un nuevo entorno. Restaura admisión original. Nunca compartas contraseñas, JWT, refresh ni secretos MFA.
