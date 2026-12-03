# Índice de solicitudes, en el orden de la colección

Las búsquedas exactas de Personas, Empresas y Cobros usan POST `/buscar` con `id`; `data` es una lista, no un objeto. Las ediciones usan PATCH con RowVersion. Las listas de Flujos, Estructura y cuentas personales usan POST `/listar`; Auditoría usa POST `/api/organizaciones/auditoria/listar` con `organizacionId` opcional. Operador y Consulta no pueden listar ni buscar clientes. La colección contiene 115 solicitudes para Auth, Clientes y Cobros.


Lee primero la [guía de ejecución](../docs/POSTMAN.es.md). Las etiquetas coinciden con las solicitudes importables. No ejecutar todos los grupos de forma consecutiva. El cuerpo completo, headers, pruebas y autorización están en el JSON importable. Las columnas de salida son capturas declaradas en scripts, no resultados observados.

## Idempotencia

En una organización y base aisladas, ejecutar 04.01, 04.04 y 04.05 en ese orden, conforme a sus precondiciones. 04.05 comprueba la repetición idempotente del abono; conservar la misma clave y cuerpo. 04.09 y 04.11 comprueban el pago total y su repetición. Las variantes de representación de UUID y claves inválidas se verifican mediante xUnit y SQL aislado. Si el resultado de una escritura es incierto, no regenerar su clave ni repetir una creación a ciegas.

## 00 · Disponibilidad

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 00.04 · Auth readiness SQL | `GET {{authUrl}}/health/ready` | `authUrl` | HTTP 200 |
| 00.05 · Clientes readiness SQL y Auth | `GET {{clientesUrl}}/health/ready` | `clientesUrl` | HTTP 200 |
| 00.06 · Cobros readiness y dependencias | `GET {{cobrosUrl}}/health/ready` | `cobrosUrl` | HTTP 200 |

## 01 · Primer Global y MFA

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 01.01 · 01 Login Global inicial (MFA aún no activa) | `POST {{authUrl}}/api/auth/login` | `adminEmail`, `adminPassword`, `authUrl` | Login 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `globalUserId`, `refreshToken` |
| 01.02 · Preparar autenticador (solo si NO está activo) | `POST {{authUrl}}/api/auth/mfa/setup` | `adminPassword`, `authUrl`, `globalAccessToken` | HTTP 200 |
| 01.03 · Activar MFA (solo una vez) | `POST {{authUrl}}/api/auth/mfa/enable` | `adminCodigoMfa`, `authUrl`, `globalAccessToken` | HTTP 204 |
| 01.04 · 04 Login Global con TOTP vigente | `POST {{authUrl}}/api/auth/login` | `adminCodigoMfa`, `adminEmail`, `adminPassword`, `authUrl` | Login 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `globalUserId`, `refreshToken` |
| 01.08 · Listar sesiones propias | `POST {{authUrl}}/api/auth/sessions` | `authUrl`, `globalAccessToken` | HTTP 200 |

## 02 · Organizaciones y contexto (flujo principal)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 02.01 · Crear organización y administradores | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaDocumento`, `adminEmpresaEmail`, `adminEmpresaPassword`, `authUrl`, `globalAccessToken`, `organizacionNIT`, `organizacionNombre` | HTTP 201 → `adminEmpresaUserId`, `organizacionId` |
| 02.03 · Ingresar como Global (rota contexto) | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |

## 03 · Clientes: Personas y Empresas

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 03.01 · Crear persona natural y guardar personaId | `POST {{clientesUrl}}/api/personas` | `accessToken`, `clientesUrl` | Persona 201; RowVersion de 8 bytes en Base64; Documento de prueba capturado → `personaDocumento`, `personaId`, `personaRowVersion` |
| 03.01a · Documento equivalente con guion: 409 (DB-05) | `POST {{clientesUrl}}/api/personas` | `accessToken`, `clientesUrl`, `personaDocumentoVariante` | Documento equivalente rechazado: 409 |
| 03.02 · Crear empresa cliente y guardar empresaId | `POST {{clientesUrl}}/api/empresas` | `accessToken`, `clientesUrl` | Empresa 201; RowVersion de 8 bytes en Base64; Version empresarial presente → `empresaDetailRowVersionJson`, `empresaId`, `empresaPersonaRowVersion` |
| 03.05 · Actualizar persona | `PATCH {{clientesUrl}}/api/personas/{{personaId}}` | `accessToken`, `clientesUrl`, `personaId`, `personaRowVersion` | HTTP 200; RowVersion de 8 bytes en Base64; Version renovada → `personaOldRowVersion`, `personaRowVersion` |
| 03.05a · Persona: versión obsoleta | `PATCH {{clientesUrl}}/api/personas/{{personaId}}` | `accessToken`, `clientesUrl`, `personaId`, `personaOldRowVersion` | HTTP 409 |
| 03.05c · Persona: comprobar cambios conservados | `POST {{clientesUrl}}/api/personas/buscar` | `accessToken`, `clientesUrl`, `personaId` | Búsqueda exacta: un registro con el ID solicitado; HTTP 200; Teléfono conservado; Versión conservada |
| 03.08 · Actualizar empresa cliente | `PATCH {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaDetailRowVersionJson`, `empresaId`, `empresaPersonaRowVersion` | HTTP 200; RowVersion de 8 bytes en Base64; Version renovada; Version empresarial presente; Version empresarial renovada → `empresaDetailRowVersionJson`, `empresaOldDetailRowVersionJson`, `empresaOldPersonaRowVersion`, `empresaPersonaRowVersion` |
| 03.08b · Empresa: versión del detalle obsoleta | `PATCH {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaId`, `empresaOldDetailRowVersionJson`, `empresaPersonaRowVersion` | HTTP 409 |
| 03.08d · Empresa: comprobar ambas filas conservadas | `POST {{clientesUrl}}/api/empresas/buscar` | `accessToken`, `clientesUrl`, `empresaId` | Búsqueda exacta: un registro con el ID solicitado; HTTP 200; Razón social conservada; Nombre comercial conservado; Ambas versiones conservadas |

## 04 · Cobros, pagos, abonos e idempotencia

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 04.01 · Crear cobro individual COP 500000 | `POST {{cobrosUrl}}/api/cobros` | `accessToken`, `cobroCreateKey`, `cobrosUrl`, `fechaVencimiento`, `personaId` | Cobro individual 201; Datos devueltos → `cobroCreateKey`, `cobroId` |
| 04.04 · Abono COP 200000 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Movimiento abono → `abonoId`, `abonoKey` |
| 04.05 · Reintento mismo abono (idempotente) | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Reutilización idempotente: mismo movimiento |
| 04.06 · Saldo restante COP 300000 | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/saldo` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Saldo COP 300000, parcial |
| 04.07 · Sobrepago: rechazo esperado 409 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoExcesivoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 409 → `abonoExcesivoKey` |
| 04.08 · Clave idempotente con monto distinto: 409 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 409 |
| 04.09 · Pago total COP 300000 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/pagos` | `accessToken`, `cobroId`, `cobrosUrl`, `pagoTotalKey` | HTTP 200; Movimiento pago total → `pagoTotalId`, `pagoTotalKey` |
| 04.11 · Reintento del pago (idempotencia) | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/pagos` | `accessToken`, `cobroId`, `cobrosUrl`, `pagoTotalKey` | HTTP 200; Pago idempotente sin duplicación |
| 04.10 · Saldo final cero | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/saldo` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Cobro saldado |
| 04.12 · Historial: dos movimientos | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/movimientos` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Dos movimientos históricos; Montos abonado y pagado |
| 04.16 · Crear cobro empresarial pendiente | `POST {{cobrosUrl}}/api/cobros` | `accessToken`, `cobroEmpresaKey`, `cobrosUrl`, `empresaId`, `fechaVencimiento` | Cobro empresarial 201; Datos devueltos; RowVersion de 8 bytes en Base64 → `cobroEmpresaId`, `cobroEmpresaKey`, `cobroEmpresaRowVersion` |
| 04.17 · Actualizar cobro empresarial | `PATCH {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `accessToken`, `cobroEmpresaId`, `cobroEmpresaRowVersion`, `cobrosUrl`, `fechaVencimiento` | HTTP 200; RowVersion de 8 bytes en Base64; Version renovada → `cobroEmpresaOldRowVersion`, `cobroEmpresaRowVersion` |
| 04.17a · Cobro: versión obsoleta | `PATCH {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `accessToken`, `cobroEmpresaId`, `cobroEmpresaOldRowVersion`, `cobrosUrl`, `fechaVencimiento` | HTTP 409 |
| 04.17c · Cobro: comprobar edición y saldo conservados | `POST {{cobrosUrl}}/api/cobros/buscar` | `accessToken`, `cobroEmpresaId`, `cobrosUrl` | Búsqueda exacta: un registro con el ID solicitado; HTTP 200; Descripción conservada; Saldo conservado; Versión conservada |

## 05 · Onboarding administrativo sin correo

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 05.01 · Crear Operador asociado a organización | `POST {{authUrl}}/api/organizaciones/{{organizacionId}}/usuarios` | `authUrl`, `demoUserDocumento`, `demoUserEmail`, `demoUserPassword`, `globalAccessToken`, `organizacionId` | HTTP 201 → `demoUserId` |
| 05.02 · Login inicial Admin Empresa | `POST {{authUrl}}/api/auth/login` | `adminEmpresaEmail`, `adminEmpresaPassword`, `authUrl` | HTTP 200 → `adminInitialToken`, `adminInitialTokenRefresh`, `adminInitialTokenUserId` |
| 05.03 · Cambio obligatorio Admin Empresa | `POST {{authUrl}}/api/auth/password/change` | `adminEmpresaNewPassword`, `adminEmpresaPassword`, `adminInitialToken`, `authUrl` | HTTP 204 |
| 05.04 · Login inicial Operador | `POST {{authUrl}}/api/auth/login` | `authUrl`, `demoUserEmail`, `demoUserPassword` | HTTP 200 → `operatorInitialToken`, `operatorInitialTokenRefresh`, `operatorInitialTokenUserId` |
| 05.05 · Cambio obligatorio Operador | `POST {{authUrl}}/api/auth/password/change` | `authUrl`, `demoUserNewPassword`, `demoUserPassword`, `operatorInitialToken` | HTTP 204 |
| 05.06 · Login Administrador de Empresa | `POST {{authUrl}}/api/auth/login` | `adminEmpresaCodigoMfa`, `adminEmpresaEmail`, `adminEmpresaNewPassword`, `authUrl` | HTTP 200 → `adminEmpresaRefreshToken`, `adminEmpresaToken`, `adminEmpresaUserId` |
| 05.07 · MFA setup Admin Empresa (solo si no activo) | `POST {{authUrl}}/api/auth/mfa/setup` | `adminEmpresaNewPassword`, `adminEmpresaToken`, `authUrl` | HTTP 200 |
| 05.08 · MFA enable Admin Empresa (solo una vez) | `POST {{authUrl}}/api/auth/mfa/enable` | `adminEmpresaCodigoMfa`, `adminEmpresaToken`, `authUrl` | HTTP 204 |
| 05.09 · Nuevo login Admin Empresa con MFA | `POST {{authUrl}}/api/auth/login` | `adminEmpresaCodigoMfa`, `adminEmpresaEmail`, `adminEmpresaNewPassword`, `authUrl` | HTTP 200 → `adminEmpresaRefreshToken`, `adminEmpresaToken`, `adminEmpresaUserId` |
| 05.10 · Contexto Admin Empresa | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `adminEmpresaToken`, `authUrl`, `organizacionId` | HTTP 200 → `adminEmpresaRefreshToken`, `adminEmpresaToken`, `adminEmpresaUserId`, `responsable1Contexto` |
| 05.11 · Login Operador | `POST {{authUrl}}/api/auth/login` | `authUrl`, `demoUserEmail`, `demoUserNewPassword` | HTTP 200 → `operadorRefreshToken`, `operadorToken`, `operadorUserId` |
| 05.12 · Contexto Operador | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `operadorToken`, `organizacionId` | HTTP 200 → `operadorRefreshToken`, `operadorToken`, `operadorUserId`, `responsable2Contexto` |

## 06 · Estructura empresarial (Global en organización A)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 06.02 · Crear sucursal de prueba | `POST {{authUrl}}/api/estructura/unidades` | `authUrl`, `contextoId`, `globalAccessToken`, `organizacionId`, `runSuffix` | HTTP 201 → `sucursalId`, `sucursalVersion` |
| 06.05 · Asignar operador a sucursal recién creada | `PATCH {{authUrl}}/api/estructura/sucursales/{{sucursalId}}/asignaciones/{{demoUserId}}` | `authUrl`, `contextoId`, `demoUserId`, `globalAccessToken`, `organizacionId`, `sucursalId` | HTTP 204 |
| 06.06 · Operador lista sucursales propias | `POST {{authUrl}}/api/estructura/sucursales/propias/listar` | `authUrl`, `operadorToken` | HTTP 200; Sucursal asignada visible para Operador |

## 07 · Módulos y conciliación (Global en A)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 07.01 · Catálogo y versiones | `GET {{authUrl}}/api/modulos/actual` | `authUrl`, `globalAccessToken` | HTTP 200 → `contextoId`, `moduloVersion` |
| 07.03 · Conciliación del cobro de A | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/conciliacion` | `cobroId`, `cobrosUrl`, `globalAccessToken` | HTTP 200 |
| 07.04 · Pausar altas de Cobros | `PATCH {{authUrl}}/api/modulos/cobros/admision` | `authUrl`, `contextoId`, `globalAccessToken`, `moduloVersion`, `organizacionId` | HTTP 204 |
| 07.05 · Admisión durante pausa | `GET {{authUrl}}/api/modulos/admision/cobros` | `authUrl`, `globalAccessToken` | HTTP 409 |
| 07.06 · Catálogo y versiones | `GET {{authUrl}}/api/modulos/actual` | `authUrl`, `globalAccessToken` | HTTP 200 → `contextoId`, `moduloVersion` |
| 07.07 · Reanudar altas de Cobros | `PATCH {{authUrl}}/api/modulos/cobros/admision` | `authUrl`, `contextoId`, `globalAccessToken`, `moduloVersion`, `organizacionId` | HTTP 204 |
| 07.08 · Admisión tras reanudar | `GET {{authUrl}}/api/modulos/admision/cobros` | `authUrl`, `globalAccessToken` | HTTP 204 |

## 08 · Flujos de aprobación (Global en A; tres cuentas distintas)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 08.03 · Guardar regla de dos etapas | `POST {{authUrl}}/api/flujos/reglas` | `adminEmpresaUserId`, `authUrl`, `contextoId`, `demoUserId`, `globalAccessToken`, `organizacionId`, `runSuffix` | HTTP 201 → `reglaCodigo`, `reglaVersion` |
| 08.04 · Crear solicitud | `POST {{authUrl}}/api/flujos/solicitudes` | `authUrl`, `contextoId`, `globalAccessToken`, `organizacionId`, `reglaCodigo`, `reglaVersion`, `solicitudId` | HTTP 200 → `solicitudId`, `solicitudVersion` |
| 08.06 · Aprobar etapa 1 (sesión responsable 1) | `PUT {{authUrl}}/api/flujos/solicitudes/{{solicitudId}}/decision` | `adminEmpresaToken`, `authUrl`, `organizacionId`, `responsable1Contexto`, `solicitudId`, `solicitudVersion` | HTTP 200 → `solicitudVersion` |
| 08.07 · Aprobar etapa 2 (sesión responsable 2) | `PUT {{authUrl}}/api/flujos/solicitudes/{{solicitudId}}/decision` | `authUrl`, `operadorToken`, `organizacionId`, `responsable2Contexto`, `solicitudId`, `solicitudVersion` | HTTP 200 → `solicitudVersion` |

## 09 · Cuenta personal (Global sin contexto; sesión personal separada)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 09.01 · Salir de A (Global) | `POST {{authUrl}}/api/auth/contexto/salir` | `authUrl`, `globalAccessToken` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |
| 15.08 · Clientes sin organización: 403 | `POST {{clientesUrl}}/api/personas/listar` | `clientesUrl`, `globalAccessToken` | HTTP 403 |
| 15.10 · JWT de contexto antiguo: 401 | `GET {{authUrl}}/api/auth/session/validate` | `authUrl`, `orgContextToken` | HTTP 401 |
| 09.03 · Crear cuenta personal | `POST {{authUrl}}/api/personal/cuentas` | `authUrl`, `globalAccessToken`, `personalDocumento`, `personalEmail`, `personalPassword` | HTTP 201 → `personalId`, `personalVersion` |
| 09.04 · Login inicial personal | `POST {{authUrl}}/api/auth/login` | `authUrl`, `personalEmail`, `personalPassword` | HTTP 200 → `personalInitialToken`, `personalInitialTokenRefresh`, `personalInitialTokenUserId` |
| 09.05 · Cambiar contraseña inicial personal | `POST {{authUrl}}/api/auth/password/change` | `authUrl`, `personalInitialToken`, `personalNewPassword`, `personalPassword` | HTTP 204 |
| 09.06 · Login personal definitivo | `POST {{authUrl}}/api/auth/login` | `authUrl`, `personalEmail`, `personalNewPassword` | HTTP 200 → `personalToken`, `personalTokenRefresh`, `personalTokenUserId` |
| 09.08 · Crear espacio propio | `POST {{authUrl}}/api/personal/espacio` | `authUrl`, `personalToken` | HTTP 201 → `espacioVersion` |
| 09.09 · Actualizar espacio propio | `PATCH {{authUrl}}/api/personal/espacio` | `authUrl`, `espacioVersion`, `personalToken` | HTTP 200 → `espacioVersion` |
| 09.07 · Verificar espacio propio después de editar | `GET {{authUrl}}/api/personal/espacio` | `authUrl`, `personalToken` | HTTP 200; Espacio propio actualizado |

## 11 · Seguridad y aislamiento: casos negativos

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 11.01 · /usuarios/me sin JWT → 401 esperado | `GET {{authUrl}}/api/usuarios/me` | `authUrl` | HTTP 401 |
| 11.06 · Operador no puede leer persona de su organización → 403 | `POST {{clientesUrl}}/api/personas/buscar` | `clientesUrl`, `operadorToken`, `personaId` | HTTP 403 |
| 11.06a · Operador obtiene referencia reducida de cobro | `GET {{clientesUrl}}/api/personas/{{personaId}}/cobro` | `clientesUrl`, `operadorToken`, `personaId` | HTTP 200; Referencia del cliente solicitado |
| 11.07 · Admin Empresa no puede crear organización → 403 | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaDocumento`, `adminEmpresaEmail`, `adminEmpresaPassword`, `adminEmpresaToken`, `authUrl`, `organizacionNIT` | HTTP 403 |

## 12 · Aislamiento entre dos organizaciones (MANUAL)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 12.01 · Crear organización B con administrador | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaBDocumento`, `adminEmpresaBEmail`, `adminEmpresaBPassword`, `authUrl`, `globalAccessToken`, `organizacionBNIT` | HTTP 201 → `organizacionBId` |
| 12.02 · Global ingresa a B (invalida contexto anterior) | `POST {{authUrl}}/api/auth/contexto/{{organizacionBId}}` | `authUrl`, `globalAccessToken`, `organizacionBId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgBToken`, `refreshToken` |
| 12.03 · Crear persona solo de organización B | `POST {{clientesUrl}}/api/personas` | `clientesUrl`, `orgBToken` | HTTP 201; Version Persona B; Documento B capturado → `__auditDocumentoB`, `personaBId`, `personaBRowVersion` |
| 12.05 · Crear cobro B | `POST {{cobrosUrl}}/api/cobros` | `accessToken`, `cobroBCreateKey`, `cobrosUrl`, `fechaVencimiento`, `personaBId` | Cobro individual 201; Datos devueltos → `cobroBCreateKey`, `cobroBId` |

## 13 · Seguridad de cuenta: sesiones, correo y recuperación (MANUAL)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 13.02 · Refresh token de contexto (rotación) | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `refreshToken` | HTTP 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |
| 13.05 · Solicitar recuperación de contraseña [correo deshabilitado: 403] | `POST {{authUrl}}/api/auth/email/recuperacion/solicitar` | `adminEmail`, `authUrl` | Correo deshabilitado: HTTP 403 |
| 13.07 · Revocar una sesión propia | `DELETE {{authUrl}}/api/auth/sessions/{{sesionId}}` | `authUrl`, `globalAccessToken`, `sesionId` | HTTP 204 |
| 13.09 · Cerrar todas las sesiones | `POST {{authUrl}}/api/auth/logout-all` | `authUrl`, `globalAccessToken` | HTTP 204 |

## 15 · Organizaciones: administración y seguridad (MANUAL)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 15.01 · Detalle administrativo / captura RowVersion | `GET {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `orgData`, `rowVersion` |
| 15.02 · Actualizar ficha (concurrencia optimista) | `PATCH {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId`, `organizacionNombre`, `rowVersion` | HTTP 200 → `rowVersion` |
| 15.06 · Auditoría filtrada | `POST {{authUrl}}/api/organizaciones/auditoria/listar` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 15.13 · Operador intenta consultar otra empresa: 404 | `GET {{authUrl}}/api/organizaciones/{{organizacionBId}}` | `authUrl`, `operadorToken`, `organizacionBId` | HTTP 404 |
| 15.14 · Registro público cerrado: 403 | `POST {{authUrl}}/api/auth/register` | `authUrl`, `demoUserEmail`, `demoUserPassword` | HTTP 403 |

## 17 · Browser cookie transport (MANUAL, same origin / local Development)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 17.01 · Browser login — cookie jar enabled | `POST {{authUrl}}/api/auth/login` | `adminCodigoMfa`, `adminEmail`, `adminPassword`, `authUrl`, `browserHandle` | HTTP 200 → `browserAccessToken`, `browserHandle` |
| 17.02 · Browser refresh — no body credential | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 200 → `browserAccessToken` |
| 17.05 · Reject foreign origin | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 403 |
| 17.06 · Browser logout | `POST {{authUrl}}/api/auth/logout` | `authUrl`, `browserAccessToken`, `browserHandle` | HTTP 204 |
| 17.07 · Reject refresh after logout | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 401 |

## 18 · Seguridad reforzada (MANUAL, solo local)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 18.04 · Admin A no modifica persona B | `PATCH {{clientesUrl}}/api/personas/{{personaBId}}` | `adminEmpresaToken`, `clientesUrl`, `personaBId`, `personaBRowVersion` | Estado esperado [404] |
| 18.07 · Admin A no abona cobro B | `POST {{cobrosUrl}}/api/cobros/{{cobroBId}}/abonos` | `adminEmpresaToken`, `cobroBId`, `cobrosUrl` | Estado esperado [404] |

## 19 · Regresión de seguridad (MANUAL, no ejecutar como runner)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 19.05 · Global no puede desactivar MFA | `POST {{authUrl}}/api/auth/mfa/disable` | `adminCodigoMfa`, `adminPassword`, `authUrl`, `globalAccessToken` | HTTP 403 |

## 20 · Gestión empresarial nueva — ejecutar manualmente en validación

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 20.01 · Listar usuarios por membresía | `POST {{authUrl}}/api/usuarios/gestion/listar` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 20.03 · Asignar membresía (selección explícita) | `POST {{authUrl}}/api/usuarios/gestion/membresias/lote` | `authUrl`, `demoUserId`, `globalAccessToken`, `membresiaVersion`, `organizacionBId`, `organizacionId` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.04 · Desactivar membresía | `POST {{authUrl}}/api/usuarios/gestion/membresias/lote` | `authUrl`, `demoUserId`, `globalAccessToken`, `membresiaVersion`, `organizacionBId` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.06 · Desactivar cuenta completa (Global) | `POST {{authUrl}}/api/usuarios/gestion/cuentas/estado` | `authUrl`, `demoUserId`, `globalAccessToken`, `usuarioVersion` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.07 · Reactivar cuenta completa (Global) | `POST {{authUrl}}/api/usuarios/gestion/cuentas/estado` | `authUrl`, `demoUserId`, `globalAccessToken`, `usuarioVersion` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.09 · Editar acceso con verificación de versión lógica | `PATCH {{authUrl}}/api/usuarios/gestion/{{organizacionId}}/{{demoUserId}}/membresia` | `authUrl`, `demoUserId`, `globalAccessToken`, `membresiaVersion`, `organizacionId`, `permisosAnteriores` | HTTP 204 |
| 20.10 · Admin Empresa no consulta auditoría propia | `POST {{authUrl}}/api/organizaciones/auditoria/listar` | `adminEmpresaToken`, `authUrl`, `organizacionId` | HTTP 403 |

## 22 · Estado empresarial individual y masivo (MANUAL, solo validación)

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 22.01 · Consultar impacto de desactivación | `POST {{authUrl}}/api/organizaciones/estado/impacto` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 22.02 · Desactivar lote confirmado | `POST {{authUrl}}/api/organizaciones/estado/lote` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200; Dos organizaciones distintas cambiadas |
| 16.02 · Validar sesión operador revocada | `GET {{authUrl}}/api/auth/session/validate` | `authUrl`, `operadorToken` | HTTP 401 |
| 22.03 · Consultar impacto de reactivación | `POST {{authUrl}}/api/organizaciones/estado/impacto` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 22.04 · Reactivar lote confirmado | `POST {{authUrl}}/api/organizaciones/estado/lote` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200; Dos organizaciones distintas cambiadas |

## 23 · Regresión aislada — 01 · Negativas 401 / 403

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 23.02 · Clientes POST personas/listar sin JWT -> 401 | `POST {{clientesUrl}}/api/personas/listar` | `clientesUrl` | HTTP 401 |
| 23.03 · Cobros POST cobros/listar JWT malformado -> 401 | `POST {{cobrosUrl}}/api/cobros/listar` | `cobrosUrl` | HTTP 401 |

## 24 · Regresión aislada — 02 · Aislamiento POST Personas

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 24.01 · Administrador A lista personas A -> 200 | `POST {{clientesUrl}}/api/personas/listar` | `adminEmpresaToken`, `clientesUrl` | HTTP 200; Pagina y registros; Persona A visible |
| 24.04 · Organización B filtra su documento (POST) -> 200 con registro | `POST {{clientesUrl}}/api/personas/listar` | `__auditDocumentoB`, `clientesUrl`, `orgBToken` | HTTP 200; Pagina y registros; Registro esperado en su organizacion |
| 24.05 · Administrador A filtra documento B (POST) -> 200 vacío | `POST {{clientesUrl}}/api/personas/listar` | `__auditDocumentoB`, `adminEmpresaToken`, `clientesUrl` | HTTP 200; Pagina y registros; Ningun registro de otra empresa |
| 24.06 · Administrador A no consulta persona B -> 404 | `POST {{clientesUrl}}/api/personas/buscar` | `adminEmpresaToken`, `clientesUrl`, `personaBId` | HTTP 404 |

## 25 · Regresión aislada — 03 · Aislamiento POST Cobros y validaciones

| Solicitud | HTTP / ruta | Variables de entrada | Aserciones / capturas |
|---|---|---|---|
| 25.01 · Administrador A lista cobros suyos (POST) -> 200 | `POST {{cobrosUrl}}/api/cobros/listar` | `adminEmpresaToken`, `cobrosUrl`, `empresaId` | HTTP 200; Pagina y registros; Registro esperado en su organizacion |
| 25.02 · Organización B lista cobros de persona A (POST) -> 200 vacío | `POST {{cobrosUrl}}/api/cobros/listar` | `cobrosUrl`, `empresaId`, `orgBToken` | HTTP 200; Pagina y registros; Ningun registro de otra empresa |
| 25.03 · Organización B no consulta cobro A -> 404 | `POST {{cobrosUrl}}/api/cobros/buscar` | `cobroEmpresaId`, `cobrosUrl`, `orgBToken` | HTTP 404 |

## Concurrencia administrativa

Antes de 20.03, 20.04, 20.06, 20.07 y 20.09 usa 20.01 con la organización y usuario exactos y copia `membresiaVersion` o `version` a `usuarioVersion` según el contrato; relee después de cada escritura. No se deben conceder `clientes.read` al Operador en 05.01 ni 20.09. Para conflictos administrativos y variantes de campos, consulta la cobertura xUnit/SQL en la guía de pruebas. 03.01a requiere la migración de identidad documental canónica. No ejecutar toda la colección.
