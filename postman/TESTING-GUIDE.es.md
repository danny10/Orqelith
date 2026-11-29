> **Estado vigente E1-R9 / E6 (29/11/2026):** 12/12 bloques y 40/40 solicitudes P01–P03 aprobados; 551/551 pruebas automatizadas no SQL. Consulte [acta y pendientes](../docs/VALIDACION-E1-R9.es.md). Formato C# y Gitleaks del código limpio E5 aprobados; original actualizado, 34/34 migraciones y arranque local confirmado. Las cifras anteriores son históricas. CI remoto, historial Git, CodeQL, pruebas SQL aisladas, instalación limpia y producción pendientes.

# Índice de solicitudes, en el orden de la colección

Lee primero la [guía de ejecución](../docs/POSTMAN.es.md). Las etiquetas exactas de Postman se conservan. No ejecutar todos los grupos de forma consecutiva. El cuerpo completo, headers, pruebas y autorización están en el JSON importable. Las columnas de salida son capturas declaradas en scripts, no resultados observados.

## Regresión adicional de idempotencia (ORQ-AUD-001)

Solo en una organización y base de pruebas aisladas, ejecuta 04.01, 04.04 y 04.05 en el orden indicado (con sus precondiciones). Para probar otra representación del mismo UUID, duplica 04.05 y en la copia sustituye únicamente la cabecera `Idempotency-Key` por el valor actual de `abonoKey` sin guiones o entre llaves. No ejecutes 04.04 otra vez: su script genera una clave nueva. Conserva cuerpo, token, organización y usuario. Espera 200, el mismo `abonoId`, saldo sin cambio y un único movimiento. Para pago total, repite el procedimiento con 04.09 y una copia de 04.11 usando `pagoTotalKey` y `pagoTotalId`. Para UUID cero, usa una copia de la solicitud con la cabecera `00000000-0000-0000-0000-000000000000` y elimina de esa copia las aserciones de éxito: espera 400 y ausencia de cambios. No hagas estas pruebas contra datos originales. El JSON principal conserva 207 solicitudes; estos escenarios adicionales son manuales y no se acreditan como ejecutados en Postman. Si el resultado de una creación es incierto, conserva su clave y cuerpo; no vuelvas a ejecutar un script que regenere la clave.

## 00 · Disponibilidad

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 00.01 · 31 Health Auth | `GET {{authUrl}}/health` | `authUrl` | HTTP 200 |
| 00.02 · 32 Health Clientes | `GET {{clientesUrl}}/health` | `clientesUrl` | HTTP 200 |
| 00.03 · 33 Health Cobros | `GET {{cobrosUrl}}/health` | `cobrosUrl` | HTTP 200 |
| 00.04 · Auth readiness SQL | `GET {{authUrl}}/health/ready` | `authUrl` | HTTP 200 |
| 00.05 · Clientes readiness SQL y Auth | `GET {{clientesUrl}}/health/ready` | `clientesUrl` | HTTP 200 |
| 00.06 · Cobros readiness y dependencias | `GET {{cobrosUrl}}/health/ready` | `cobrosUrl` | HTTP 200 |

## 01 · Primer Global y MFA

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 01.01 · 01 Login Global inicial (MFA aún no activa) | `POST {{authUrl}}/api/auth/login` | `adminEmail`, `adminPassword`, `authUrl` | Login 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `globalUserId`, `refreshToken` |
| 01.02 · Preparar autenticador (solo si NO está activo) | `POST {{authUrl}}/api/auth/mfa/setup` | `adminPassword`, `authUrl`, `globalAccessToken` | HTTP 200 |
| 01.03 · Activar MFA (solo una vez) | `POST {{authUrl}}/api/auth/mfa/enable` | `adminCodigoMfa`, `authUrl`, `globalAccessToken` | HTTP 204 |
| 01.04 · 04 Login Global con TOTP vigente | `POST {{authUrl}}/api/auth/login` | `adminCodigoMfa`, `adminEmail`, `adminPassword`, `authUrl` | Login 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `globalUserId`, `refreshToken` |
| 01.05 · Mi usuario actual | `GET {{authUrl}}/api/usuarios/me` | `accessToken`, `authUrl` | Mi usuario 200 |
| 01.06 · Listar roles (Administrador Global) | `POST {{authUrl}}/api/roles` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 01.07 · Validar sesión JWT | `GET {{authUrl}}/api/auth/session/validate` | `authUrl`, `globalAccessToken` | HTTP 204 |
| 01.08 · Listar sesiones propias | `POST {{authUrl}}/api/auth/sessions` | `authUrl`, `globalAccessToken` | HTTP 200 |

## 02 · Organizaciones y contexto (flujo principal)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 02.01 · Crear organización y administradores | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaDocumento`, `adminEmpresaEmail`, `adminEmpresaPassword`, `authUrl`, `globalAccessToken`, `organizacionNIT`, `organizacionNombre` | HTTP 201 → `adminEmpresaUserId`, `organizacionId` |
| 02.02 · Listar todas las organizaciones | `POST {{authUrl}}/api/organizaciones/listar` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 02.03 · Ingresar como Global (rota contexto) | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |
| 02.04 · Ver mis membresías | `POST {{authUrl}}/api/organizaciones/mias` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 02.05 · Auditoría de organización | `POST {{authUrl}}/api/organizaciones/{{organizacionId}}/auditoria` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 |

## 03 · Clientes: Personas y Empresas

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 03.01 · Crear persona natural y guardar personaId | `POST {{clientesUrl}}/api/personas` | `accessToken`, `clientesUrl` | Persona 201 → `personaId`; → `personaRowVersion` |
| 03.02 · Crear empresa cliente y guardar empresaId | `POST {{clientesUrl}}/api/empresas` | `accessToken`, `clientesUrl` | Empresa 201 → `empresaId`; → `empresaPersonaRowVersion`, `empresaDetailRowVersionJson` |
| 03.03 · Listar personas | `POST {{clientesUrl}}/api/personas/listar` | `accessToken`, `clientesUrl` | HTTP 200; Página y total presentes |
| 03.04 · Consultar persona | `GET {{clientesUrl}}/api/personas/{{personaId}}` | `accessToken`, `clientesUrl`, `personaId` | HTTP 200; Persona correcta; → `personaRowVersion` |
| 03.05 · Actualizar persona | `PUT {{clientesUrl}}/api/personas/{{personaId}}` | `accessToken`, `clientesUrl`, `personaId`, `personaRowVersion` | HTTP 200; versiones renovadas |
| 03.05a · Persona: versión obsoleta | `PUT {{clientesUrl}}/api/personas/{{personaId}}` | `accessToken`, `clientesUrl`, `personaId`, `personaOldRowVersion` | HTTP 409 |
| 03.05b · Persona: falta versión | `PUT {{clientesUrl}}/api/personas/{{personaId}}` | `accessToken`, `clientesUrl`, `personaId` | HTTP 400 |
| 03.05c · Persona: comprobar cambios conservados | `GET {{clientesUrl}}/api/personas/{{personaId}}` | `accessToken`, `clientesUrl`, `personaId` | HTTP 200; datos/versiones conservados |
| 03.06 · Listar empresas cliente | `POST {{clientesUrl}}/api/empresas/listar` | `accessToken`, `clientesUrl` | HTTP 200; Lista de empresas; Página y total presentes |
| 03.07 · Consultar empresa cliente | `GET {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaId` | HTTP 200; Empresa correcta; → `empresaPersonaRowVersion`, `empresaDetailRowVersionJson` |
| 03.08 · Actualizar empresa cliente | `PUT {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaId`, `empresaPersonaRowVersion`, `empresaDetailRowVersionJson` | HTTP 200; versiones renovadas |
| 03.08a · Empresa: versión de Persona obsoleta | `PUT {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaDetailRowVersionJson`, `empresaId`, `empresaOldPersonaRowVersion` | HTTP 409 |
| 03.08b · Empresa: versión del detalle obsoleta | `PUT {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaId`, `empresaOldDetailRowVersionJson`, `empresaPersonaRowVersion` | HTTP 409 |
| 03.08c · Empresa: falta versión del detalle | `PUT {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaId`, `empresaPersonaRowVersion` | HTTP 400 |
| 03.08d · Empresa: comprobar ambas filas conservadas | `GET {{clientesUrl}}/api/empresas/{{empresaId}}` | `accessToken`, `clientesUrl`, `empresaId` | HTTP 200; datos/versiones conservados |

## 04 · Cobros, pagos, abonos e idempotencia

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 04.01 · Crear cobro individual COP 500000 | `POST {{cobrosUrl}}/api/cobros` | `accessToken`, `cobroCreateKey`, `cobrosUrl`, `fechaVencimiento`, `personaId` | Cobro individual 201; Datos devueltos → `cobroId` |
| 04.02 · Consultar cobro | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}` | `accessToken`, `cobroId`, `cobrosUrl` | Consultar cobro 200 |
| 04.03 · Saldo inicial COP 500000 | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/saldo` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Saldo inicial COP 500000 |
| 04.04 · Abono COP 200000 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Movimiento abono → `abonoId` |
| 04.05 · Reintento mismo abono (idempotente) | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Reutilización idempotente: mismo movimiento |
| 04.06 · Saldo restante COP 300000 | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/saldo` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Saldo COP 300000, parcial |
| 04.07 · Sobrepago: rechazo esperado 409 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoExcesivoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 409 |
| 04.08 · Clave idempotente con monto distinto: 409 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 409 |
| 04.09 · Pago total COP 300000 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/pagos` | `accessToken`, `cobroId`, `cobrosUrl`, `pagoTotalKey` | HTTP 200; Movimiento pago total → `pagoTotalId` |
| 04.10 · Saldo final cero | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/saldo` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Cobro saldado |
| 04.11 · Reintento del pago (idempotencia) | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/pagos` | `accessToken`, `cobroId`, `cobrosUrl`, `pagoTotalKey` | HTTP 200; Pago idempotente sin duplicación |
| 04.12 · Historial: dos movimientos | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/movimientos` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Dos movimientos históricos; Montos abonado y pagado |
| 04.13 · Intento de nuevo abono tras pago: 409 | `POST {{cobrosUrl}}/api/cobros/{{cobroId}}/abonos` | `abonoPagadoKey`, `accessToken`, `cobroId`, `cobrosUrl` | HTTP 409 |
| 04.14 · Consultar cobro pagado | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}` | `accessToken`, `cobroId`, `cobrosUrl` | HTTP 200; Cobro con saldo 0 y estado Pagado |
| 04.15 · Listar cobros por persona | `POST {{cobrosUrl}}/api/cobros/listar` | `accessToken`, `cobrosUrl`, `personaId` | HTTP 200; Lista de cobros; Página y total presentes |
| 04.16 · Crear cobro empresarial pendiente | `POST {{cobrosUrl}}/api/cobros` | `accessToken`, `cobroEmpresaKey`, `cobrosUrl`, `empresaId`, `fechaVencimiento` | Cobro empresarial 201; Datos devueltos → `cobroEmpresaId`; → `cobroEmpresaRowVersion` |
| 04.17 · Actualizar cobro empresarial | `PUT {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `accessToken`, `cobroEmpresaId`, `cobrosUrl`, `fechaVencimiento`, `cobroEmpresaRowVersion` | HTTP 200; versiones renovadas |
| 04.17a · Cobro: versión obsoleta | `PUT {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `accessToken`, `cobroEmpresaId`, `cobroEmpresaOldRowVersion`, `cobrosUrl`, `fechaVencimiento` | HTTP 409 |
| 04.17b · Cobro: falta versión | `PUT {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `accessToken`, `cobroEmpresaId`, `cobrosUrl`, `fechaVencimiento` | HTTP 400 |
| 04.17c · Cobro: comprobar edición y saldo conservados | `GET {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `accessToken`, `cobroEmpresaId`, `cobrosUrl` | HTTP 200; datos/versiones conservados |
| 04.18 · Consultar cobro empresarial | `GET {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `accessToken`, `cobroEmpresaId`, `cobrosUrl` | HTTP 200; Cobro empresarial correcto; → `cobroEmpresaRowVersion` |

## 05 · Onboarding administrativo sin correo

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 05.01 · Crear Operador asociado a organización | `POST {{authUrl}}/api/organizaciones/{{organizacionId}}/usuarios` | `authUrl`, `demoUserDocumento`, `demoUserEmail`, `demoUserPassword`, `globalAccessToken`, `organizacionId` | HTTP 201 → `demoUserId` |
| 05.02 · Login inicial Admin Empresa | `POST {{authUrl}}/api/auth/login` | `adminEmpresaEmail`, `adminEmpresaPassword`, `authUrl` | HTTP 200 → `adminInitialToken`, `adminInitialTokenRefresh`, `adminInitialTokenUserId` |
| 05.03 · Cambio obligatorio Admin Empresa | `POST {{authUrl}}/api/auth/password/change` | `adminEmpresaNewPassword`, `adminEmpresaPassword`, `adminInitialToken`, `authUrl` | HTTP 204 |
| 05.04 · Login inicial Operador | `POST {{authUrl}}/api/auth/login` | `authUrl`, `demoUserEmail`, `demoUserPassword` | HTTP 200 → `operatorInitialToken`, `operatorInitialTokenRefresh`, `operatorInitialTokenUserId` |
| 05.05 · Cambio obligatorio Operador | `POST {{authUrl}}/api/auth/password/change` | `authUrl`, `demoUserNewPassword`, `demoUserPassword`, `operatorInitialToken` | HTTP 204 |
| 05.06 · Login Administrador de Empresa | `POST {{authUrl}}/api/auth/login` | `adminEmpresaCodigoMfa`, `adminEmpresaEmail`, `adminEmpresaNewPassword`, `authUrl` | HTTP 200; HTTP 200 → `adminEmpresaRefreshToken`, `adminEmpresaToken`, `adminEmpresaUserId` |
| 05.07 · MFA setup Admin Empresa (solo si no activo) | `POST {{authUrl}}/api/auth/mfa/setup` | `adminEmpresaNewPassword`, `adminEmpresaToken`, `authUrl` | HTTP 200 |
| 05.08 · MFA enable Admin Empresa (solo una vez) | `POST {{authUrl}}/api/auth/mfa/enable` | `adminEmpresaCodigoMfa`, `adminEmpresaToken`, `authUrl` | HTTP 204 |
| 05.09 · Nuevo login Admin Empresa con MFA | `POST {{authUrl}}/api/auth/login` | `adminEmpresaCodigoMfa`, `adminEmpresaEmail`, `adminEmpresaNewPassword`, `authUrl` | HTTP 200; HTTP 200 → `adminEmpresaRefreshToken`, `adminEmpresaToken`, `adminEmpresaUserId` |
| 05.10 · Contexto Admin Empresa | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `adminEmpresaToken`, `authUrl`, `organizacionId` | HTTP 200; HTTP 200 → `adminEmpresaRefreshToken`, `adminEmpresaToken`, `adminEmpresaUserId`, `responsable1Contexto` |
| 05.11 · Login Operador | `POST {{authUrl}}/api/auth/login` | `authUrl`, `demoUserEmail`, `demoUserNewPassword` | HTTP 200; HTTP 200 → `operadorRefreshToken`, `operadorToken`, `operadorUserId` |
| 05.12 · Contexto Operador | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `operadorToken`, `organizacionId` | HTTP 200; HTTP 200 → `operadorRefreshToken`, `operadorToken`, `operadorUserId`, `responsable2Contexto` |
| 05.13 · Mis organizaciones como Operador | `POST {{authUrl}}/api/organizaciones/mias` | `authUrl`, `operadorToken` | HTTP 200 |

## 06 · Estructura empresarial (Global en organización A)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 06.01 · Listar sucursales | `GET {{authUrl}}/api/estructura/unidades?tipo=sucursal&pagina=1&tamanoPagina=50` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 06.02 · Crear sucursal de prueba | `POST {{authUrl}}/api/estructura/unidades` | `authUrl`, `contextoId`, `globalAccessToken`, `organizacionId`, `runSuffix` | HTTP 201 → `sucursalId`, `sucursalVersion` |
| 06.03 · Editar sucursal de prueba | `PUT {{authUrl}}/api/estructura/unidades/{{sucursalId}}` | `authUrl`, `contextoId`, `globalAccessToken`, `organizacionId`, `sucursalId`, `sucursalVersion` | HTTP 200 → `sucursalVersion` |
| 06.04 · Listar asignaciones | `GET {{authUrl}}/api/estructura/sucursales/{{sucursalId}}/asignaciones?pagina=1&tamanoPagina=25` | `authUrl`, `globalAccessToken`, `sucursalId` | HTTP 200 → `asignacionVersion` |
| 06.05 · Asignar operador (versión de listado; null para nueva) | `PUT {{authUrl}}/api/estructura/sucursales/{{sucursalId}}/asignaciones/{{demoUserId}}` | `asignacionVersion`, `authUrl`, `contextoId`, `demoUserId`, `globalAccessToken`, `organizacionId`, `sucursalId` | HTTP 204 |
| 06.06 · Operador lista sucursales propias | `GET {{authUrl}}/api/estructura/sucursales/propias?pagina=1&tamanoPagina=25` | `authUrl`, `operadorToken` | HTTP 200 |
| 06.07 · Operador comprueba asignación propia | `GET {{authUrl}}/api/estructura/sucursales/{{sucursalId}}/asignaciones/propia` | `authUrl`, `operadorToken`, `sucursalId` | HTTP 204 |

## 07 · Módulos y conciliación (Global en A)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 07.01 · Catálogo y versiones | `GET {{authUrl}}/api/modulos/actual` | `authUrl`, `globalAccessToken` | HTTP 200 → `contextoId`, `moduloVersion` |
| 07.02 · Admisión Cobros habilitada | `GET {{authUrl}}/api/modulos/admision/cobros` | `authUrl`, `globalAccessToken` | HTTP 204 |
| 07.03 · Conciliación del cobro de A | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/conciliacion` | `cobroId`, `cobrosUrl`, `globalAccessToken` | HTTP 200 |
| 07.04 · Pausar altas de Cobros | `PUT {{authUrl}}/api/modulos/cobros/admision` | `authUrl`, `contextoId`, `globalAccessToken`, `moduloVersion`, `organizacionId` | HTTP 204 |
| 07.05 · Admisión durante pausa | `GET {{authUrl}}/api/modulos/admision/cobros` | `authUrl`, `globalAccessToken` | HTTP 409 |
| 07.06 · Catálogo y versiones | `GET {{authUrl}}/api/modulos/actual` | `authUrl`, `globalAccessToken` | HTTP 200 → `contextoId`, `moduloVersion` |
| 07.07 · Reanudar altas de Cobros | `PUT {{authUrl}}/api/modulos/cobros/admision` | `authUrl`, `contextoId`, `globalAccessToken`, `moduloVersion`, `organizacionId` | HTTP 204 |
| 07.08 · Admisión tras reanudar | `GET {{authUrl}}/api/modulos/admision/cobros` | `authUrl`, `globalAccessToken` | HTTP 204 |

## 08 · Flujos de aprobación (Global en A; tres cuentas distintas)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 08.01 · Listar reglas | `GET {{authUrl}}/api/flujos/reglas?pagina=1&tamanoPagina=50` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 08.02 · Listar responsables elegibles | `GET {{authUrl}}/api/flujos/responsables?pagina=1&tamanoPagina=50` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 08.03 · Guardar regla de dos etapas | `PUT {{authUrl}}/api/flujos/reglas` | `adminEmpresaUserId`, `authUrl`, `contextoId`, `demoUserId`, `globalAccessToken`, `organizacionId`, `runSuffix` | HTTP 200 → `reglaCodigo`, `reglaVersion` |
| 08.04 · Crear solicitud | `POST {{authUrl}}/api/flujos/solicitudes` | `authUrl`, `contextoId`, `globalAccessToken`, `organizacionId`, `reglaCodigo`, `reglaVersion`, `solicitudId` | HTTP 200 → `solicitudVersion` |
| 08.05 · Listar solicitudes | `GET {{authUrl}}/api/flujos/solicitudes?pagina=1&tamanoPagina=50` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 08.06 · Aprobar etapa 1 (sesión responsable 1) | `PUT {{authUrl}}/api/flujos/solicitudes/{{solicitudId}}/decision` | `adminEmpresaToken`, `authUrl`, `organizacionId`, `responsable1Contexto`, `solicitudId`, `solicitudVersion` | HTTP 200 → `solicitudVersion` |
| 08.07 · Aprobar etapa 2 (sesión responsable 2) | `PUT {{authUrl}}/api/flujos/solicitudes/{{solicitudId}}/decision` | `authUrl`, `operadorToken`, `organizacionId`, `responsable2Contexto`, `solicitudId`, `solicitudVersion` | HTTP 200 → `solicitudVersion` |

## 09 · Cuenta personal (Global sin contexto; sesión personal separada)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 09.01 · Salir de A (Global) | `POST {{authUrl}}/api/auth/contexto/salir` | `authUrl`, `globalAccessToken` | HTTP 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `refreshToken` |
| 09.02 · Listar cuentas personales | `GET {{authUrl}}/api/personal/cuentas?pagina=1&tamanoPagina=20` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 09.03 · Crear cuenta personal | `POST {{authUrl}}/api/personal/cuentas` | `authUrl`, `globalAccessToken`, `personalDocumento`, `personalEmail`, `personalPassword` | HTTP 201 → `personalId`, `personalVersion` |
| 09.04 · Login inicial personal | `POST {{authUrl}}/api/auth/login` | `authUrl`, `personalEmail`, `personalPassword` | HTTP 200 → `personalInitialToken`, `personalInitialTokenRefresh`, `personalInitialTokenUserId` |
| 09.05 · Cambiar contraseña inicial personal | `POST {{authUrl}}/api/auth/password/change` | `authUrl`, `personalInitialToken`, `personalNewPassword`, `personalPassword` | HTTP 204 |
| 09.06 · Login personal definitivo | `POST {{authUrl}}/api/auth/login` | `authUrl`, `personalEmail`, `personalNewPassword` | HTTP 200 → `personalToken`, `personalTokenRefresh`, `personalTokenUserId` |
| 09.07 · Consultar espacio propio | `GET {{authUrl}}/api/personal/espacio` | `authUrl`, `personalToken` | HTTP 200 |
| 09.08 · Crear espacio propio | `POST {{authUrl}}/api/personal/espacio` | `authUrl`, `personalToken` | HTTP 201 → `espacioVersion` |
| 09.09 · Actualizar espacio propio | `PUT {{authUrl}}/api/personal/espacio` | `authUrl`, `espacioVersion`, `personalToken` | HTTP 200 → `espacioVersion` |
| 09.10 · Desactivar cuenta personal de prueba | `PUT {{authUrl}}/api/personal/cuentas/{{personalId}}/estado` | `authUrl`, `globalAccessToken`, `personalId`, `personalVersion` | HTTP 200 → `personalVersion` |
| 09.11 · Reactivar cuenta personal de prueba | `PUT {{authUrl}}/api/personal/cuentas/{{personalId}}/estado` | `authUrl`, `globalAccessToken`, `personalId`, `personalVersion` | HTTP 200 → `personalVersion` |
| 09.12 · Ingresar como Global (rota contexto) | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |

## 10 · Actividad de sesión

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 10.01 · Actividad explícita de sesión propia | `POST {{authUrl}}/api/auth/session/activity` | `accessToken`, `authUrl` | HTTP 204 |

## 11 · Seguridad y aislamiento: casos negativos

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 11.01 · /usuarios/me sin JWT → 401 esperado | `GET {{authUrl}}/api/usuarios/me` | `authUrl` | HTTP 401 |
| 11.02 · Operador no puede listar roles → 403 | `POST {{authUrl}}/api/roles` | `authUrl`, `operadorToken` | HTTP 403 |
| 11.03 · Operador no puede crear organización → 403 | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaDocumento`, `adminEmpresaEmail`, `adminEmpresaPassword`, `authUrl`, `operadorToken`, `organizacionNIT` | HTTP 403 |
| 11.04 · Operador no puede administrar membresías → 403 | `PUT {{authUrl}}/api/organizaciones/{{organizacionId}}/miembros` | `authUrl`, `demoUserEmail`, `operadorToken`, `organizacionId` | HTTP 403 |
| 11.05 · Operador no puede crear empresa cliente → 403 | `POST {{clientesUrl}}/api/empresas` | `clientesUrl`, `operadorToken` | HTTP 403 |
| 11.06 · Operador lee persona autorizada → 200 | `GET {{clientesUrl}}/api/personas/{{personaId}}` | `clientesUrl`, `operadorToken`, `personaId` | HTTP 200 |
| 11.07 · Admin Empresa no puede crear organización → 403 | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaDocumento`, `adminEmpresaEmail`, `adminEmpresaPassword`, `adminEmpresaToken`, `authUrl`, `organizacionNIT` | HTTP 403 |
| 11.08 · Sesión sin JWT → 401 | `POST {{authUrl}}/api/auth/sessions` | `authUrl` | HTTP 401 |

## 12 · Aislamiento entre dos organizaciones (MANUAL)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 12.01 · Crear organización B con administrador | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaBDocumento`, `adminEmpresaBEmail`, `adminEmpresaBPassword`, `authUrl`, `globalAccessToken`, `organizacionBNIT` | HTTP 201 → `organizacionBId` |
| 12.02 · Global ingresa a B (invalida contexto anterior) | `POST {{authUrl}}/api/auth/contexto/{{organizacionBId}}` | `authUrl`, `globalAccessToken`, `organizacionBId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgBToken`, `refreshToken` |
| 12.03 · Crear persona solo de organización B | `POST {{clientesUrl}}/api/personas` | `clientesUrl`, `orgBToken` | HTTP 201 → `personaBId` |
| 12.04 · Crear empresa cliente B | `POST {{clientesUrl}}/api/empresas` | `accessToken`, `clientesUrl` | Empresa 201 → `empresaBId` |
| 12.05 · Crear cobro B | `POST {{cobrosUrl}}/api/cobros` | `accessToken`, `cobroBCreateKey`, `cobrosUrl`, `fechaVencimiento`, `personaBId` | Cobro individual 201; Datos devueltos → `cobroBId` |
| 12.06 · Operador organización A no ve persona B (404) | `GET {{clientesUrl}}/api/personas/{{personaBId}}` | `clientesUrl`, `operadorToken`, `personaBId` | HTTP 404 |
| 12.07 · Admin Empresa A no ve persona B (404) | `GET {{clientesUrl}}/api/personas/{{personaBId}}` | `adminEmpresaToken`, `clientesUrl`, `personaBId` | HTTP 404 |
| 12.08 · Global con contexto B sí ve persona B | `GET {{clientesUrl}}/api/personas/{{personaBId}}` | `clientesUrl`, `orgBToken`, `personaBId` | HTTP 200 |

## 13 · Seguridad de cuenta: sesiones, correo y recuperación (MANUAL)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 13.01 · Consultar sesiones propias | `POST {{authUrl}}/api/auth/sessions` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 13.02 · Refresh token de contexto (rotación) | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `refreshToken` | HTTP 200; HTTP 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |
| 13.03 · Enviar confirmación de correo al usuario actual [correo deshabilitado: 403] | `POST {{authUrl}}/api/auth/email/enviar-confirmacion` | `authUrl`, `operadorToken` | Correo deshabilitado: HTTP 403 |
| 13.04 · Confirmar correo con token recibido [token inválido: 401] | `POST {{authUrl}}/api/auth/email/confirmar` | `authUrl`, `globalUserId` | Token inválido: HTTP 401 |
| 13.05 · Solicitar recuperación de contraseña [correo deshabilitado: 403] | `POST {{authUrl}}/api/auth/email/recuperacion/solicitar` | `adminEmail`, `authUrl` | Correo deshabilitado: HTTP 403 |
| 13.06 · Confirmar recuperación de contraseña [correo deshabilitado: 403] | `POST {{authUrl}}/api/auth/email/recuperacion/confirmar` | `authUrl`, `globalUserId`, `recoveryNewPassword` | Correo deshabilitado: HTTP 403 |
| 13.07 · Revocar una sesión propia | `DELETE {{authUrl}}/api/auth/sessions/{{sesionId}}` | `authUrl`, `globalAccessToken`, `sesionId` | HTTP 204 |
| 13.08 · Logout sesión actual | `POST {{authUrl}}/api/auth/logout` | `accessToken`, `authUrl` | HTTP 204 |
| 13.09 · Cerrar todas las sesiones | `POST {{authUrl}}/api/auth/logout-all` | `authUrl`, `globalAccessToken` | HTTP 204 |

## 14 · Paginación y disponibilidad (nuevo)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 14.01 · Personas página 1 | `POST {{clientesUrl}}/api/personas/listar` | `accessToken`, `clientesUrl` | HTTP 200; Paginación |
| 14.02 · Personas página 2 | `POST {{clientesUrl}}/api/personas/listar` | `accessToken`, `clientesUrl` | HTTP 200; Paginación |
| 14.03 · Empresas página 1 | `POST {{clientesUrl}}/api/empresas/listar` | `accessToken`, `clientesUrl` | HTTP 200; Paginación |
| 14.04 · Cobros por cliente paginados | `POST {{cobrosUrl}}/api/cobros/listar` | `accessToken`, `cobrosUrl`, `personaId` | HTTP 200; Paginación |
| 14.05 · Personas tamaño inválido 101 | `POST {{clientesUrl}}/api/personas/listar` | `accessToken`, `clientesUrl` | HTTP 400 |

## 15 · Organizaciones: administración y seguridad (MANUAL)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 15.01 · Detalle administrativo / captura RowVersion | `GET {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `orgData`, `rowVersion` |
| 15.02 · Actualizar ficha (concurrencia optimista) | `PUT {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId`, `organizacionNombre`, `rowVersion` | HTTP 200 → `rowVersion` |
| 15.03 · Listar usuarios | `POST {{authUrl}}/api/organizaciones/{{organizacionId}}/usuarios/listar` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 15.04 · Actualizar membresía operador | `PUT {{authUrl}}/api/organizaciones/{{organizacionId}}/usuarios/{{demoUserId}}` | `authUrl`, `demoUserId`, `globalAccessToken`, `organizacionId`, `membresiaVersion` | HTTP 204 |
| 15.05 · Reenviar invitación pendiente (correo deshabilitado: 403) | `POST {{authUrl}}/api/organizaciones/{{organizacionId}}/usuarios/{{demoUserId}}/invitacion` | `authUrl`, `demoUserId`, `globalAccessToken`, `organizacionId` | HTTP 403 |
| 15.06 · Auditoría filtrada | `POST {{authUrl}}/api/organizaciones/{{organizacionId}}/auditoria` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 15.07 · Salir de organización (guardar JWT anterior para prueba) | `POST {{authUrl}}/api/auth/contexto/salir` | `authUrl`, `globalAccessToken` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `refreshToken` |
| 15.08 · Clientes sin organización: 403 | `POST {{clientesUrl}}/api/personas/listar` | `clientesUrl`, `globalAccessToken` | HTTP 403 |
| 15.09 · Reingresar a organización | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `refreshToken` |
| 15.10 · JWT de contexto antiguo: 401 | `GET {{authUrl}}/api/auth/session/validate` | `authUrl`, `orgContextToken` | HTTP 401 |
| 15.11 · Operador consulta su organización | `GET {{authUrl}}/api/organizaciones/actual` | `authUrl`, `operadorToken` | HTTP 200 |
| 15.12 · Operador intenta editar: 403 | `PUT {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `operadorToken`, `organizacionId`, `organizacionNombre`, `rowVersion` | HTTP 403 |
| 15.13 · Operador intenta consultar otra empresa: 404 | `GET {{authUrl}}/api/organizaciones/{{organizacionBId}}` | `authUrl`, `operadorToken`, `organizacionBId` | HTTP 404 |
| 15.14 · Registro público cerrado: 403 | `POST {{authUrl}}/api/auth/register` | `authUrl`, `demoUserEmail`, `demoUserPassword` | HTTP 403 |

## 16 · Suspensión y reactivación (MANUAL, disruptivo)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 16.01 · Suspender organización de prueba | `PATCH {{authUrl}}/api/organizaciones/{{organizacionId}}/estado` | `authUrl`, `globalAccessToken`, `organizacionId`, `rowVersion` | HTTP 200 → `rowVersion` |
| 16.02 · Validar sesión operador revocada | `GET {{authUrl}}/api/auth/session/validate` | `authUrl`, `operadorToken` | HTTP 401 |
| 16.03 · Reactivar organización | `PATCH {{authUrl}}/api/organizaciones/{{organizacionId}}/estado` | `authUrl`, `globalAccessToken`, `organizacionId`, `rowVersion` | HTTP 200 → `rowVersion` |
| 16.04 · RowVersion anterior: 409 | `PUT {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `oldRowVersion`, `organizacionId`, `organizacionNombre` | HTTP 409 |

## 17 · Browser cookie transport (MANUAL, same origin / local Development)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 17.01 · Browser login — cookie jar enabled | `POST {{authUrl}}/api/auth/login` | `adminCodigoMfa`, `adminEmail`, `adminPassword`, `authUrl`, `browserHandle` | HTTP 200 → `browserAccessToken` |
| 17.02 · Browser refresh — no body credential | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 200 → `browserAccessToken` |
| 17.03 · Browser enter organization | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `browserAccessToken`, `browserHandle`, `organizacionId` | HTTP 200 → `browserAccessToken` |
| 17.04 · Browser exit organization | `POST {{authUrl}}/api/auth/contexto/salir` | `authUrl`, `browserAccessToken`, `browserHandle` | HTTP 200 → `browserAccessToken` |
| 17.05 · Reject foreign origin | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 403 |
| 17.06 · Browser logout | `POST {{authUrl}}/api/auth/logout` | `authUrl`, `browserAccessToken`, `browserHandle` | HTTP 204 |
| 17.07 · Reject refresh after logout | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 401 |

## 18 · Seguridad reforzada (MANUAL, solo local)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 18.01 · Rate limit auth: sondeo local (200/429) | `GET {{authUrl}}/health` | `authUrl` | Estado esperado [200, 429]; Retry-After; ProblemDetails |
| 18.02 · Rate limit clientes: sondeo local (200/429) | `GET {{clientesUrl}}/health` | `clientesUrl` | Estado esperado [200, 429]; Retry-After; ProblemDetails |
| 18.03 · Rate limit cobros: sondeo local (200/429) | `GET {{cobrosUrl}}/health` | `cobrosUrl` | Estado esperado [200, 429]; Retry-After; ProblemDetails |
| 18.04 · Admin A no modifica persona B | `PUT {{clientesUrl}}/api/personas/{{personaBId}}` | `adminEmpresaToken`, `clientesUrl`, `personaBId`, `personaBRowVersion` | Estado esperado [404] |
| 18.05 · Admin A no consulta empresa cliente B | `GET {{clientesUrl}}/api/empresas/{{empresaBId}}` | `adminEmpresaToken`, `clientesUrl`, `empresaBId` | Estado esperado [404] |
| 18.06 · Admin A no consulta cobro B | `GET {{cobrosUrl}}/api/cobros/{{cobroBId}}` | `adminEmpresaToken`, `cobroBId`, `cobrosUrl` | Estado esperado [404] |
| 18.07 · Admin A no abona cobro B | `POST {{cobrosUrl}}/api/cobros/{{cobroBId}}/abonos` | `adminEmpresaToken`, `cobroBId`, `cobrosUrl` | Estado esperado [404] |
| 18.08 · Admin A no consulta auditoría de B | `POST {{authUrl}}/api/organizaciones/{{organizacionBId}}/auditoria` | `adminEmpresaToken`, `authUrl`, `organizacionBId` | Estado esperado [403, 404] |
| 18.09 · Recuperación expirada o de proveedor antiguo [correo deshabilitado: 403] | `POST {{authUrl}}/api/auth/email/recuperacion/confirmar` | `authUrl`, `globalUserId`, `recoveryNewPassword` | Correo deshabilitado: HTTP 403 |

## 19 · Regresión de seguridad (MANUAL, no ejecutar como runner)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 19.01 · Vinculación rechaza nombreCompleto | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaEmail`, `authUrl`, `globalAccessToken`, `organizacionNIT` | HTTP 400 |
| 19.02 · Vinculación rechaza password | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaEmail`, `authUrl`, `globalAccessToken`, `organizacionNIT` | HTTP 400 |
| 19.03 · Vinculación rechaza enviarInvitacion | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaEmail`, `authUrl`, `globalAccessToken`, `organizacionNIT` | HTTP 400 |
| 19.04 · Vinculación rechaza twoFactorEnabled | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaEmail`, `authUrl`, `globalAccessToken`, `organizacionNIT` | HTTP 400 |
| 19.05 · Global no puede desactivar MFA | `POST {{authUrl}}/api/auth/mfa/disable` | `adminCodigoMfa`, `authUrl`, `demoUserPassword`, `globalAccessToken` | HTTP 403 |
| 19.06 · Admin Empresa desactiva MFA | `POST {{authUrl}}/api/auth/mfa/disable` | `adminEmpresaCodigoMfa`, `adminEmpresaPassword`, `adminEmpresaToken`, `authUrl` | HTTP 204 |

## 20 · Gestión empresarial nueva — ejecutar manualmente en validación

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 20.01 · Listar usuarios por membresía | `POST {{authUrl}}/api/usuarios/gestion/listar` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 20.02 · Buscar destinos autorizados | `POST {{authUrl}}/api/usuarios/gestion/destinos` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 20.03 · Asignar membresía (selección explícita) | `POST {{authUrl}}/api/usuarios/gestion/membresias/lote` | `authUrl`, `demoUserId`, `globalAccessToken`, `organizacionBId`, `organizacionId`, `membresiaVersion` | HTTP 200 con resumen |
| 20.04 · Desactivar membresía | `POST {{authUrl}}/api/usuarios/gestion/membresias/lote` | `authUrl`, `demoUserId`, `globalAccessToken`, `organizacionBId`, `membresiaVersion` | HTTP 200 con resumen |
| 20.05 · Editar datos de cuenta | `PUT {{authUrl}}/api/usuarios/gestion/{{organizacionId}}/{{demoUserId}}` | `authUrl`, `demoUserDocumento`, `demoUserId`, `globalAccessToken`, `organizacionId`, `usuarioVersion` | HTTP 204 |
| 20.06 · Desactivar cuenta completa (Global) | `POST {{authUrl}}/api/usuarios/gestion/cuentas/estado` | `authUrl`, `demoUserId`, `globalAccessToken`, `usuarioVersion` | HTTP 200 con resumen |
| 20.07 · Reactivar cuenta completa (Global) | `POST {{authUrl}}/api/usuarios/gestion/cuentas/estado` | `authUrl`, `demoUserId`, `globalAccessToken`, `usuarioVersion` | HTTP 200 con resumen |
| 20.08 · Auditoría global | `POST {{authUrl}}/api/organizaciones/auditoria/listar` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 20.09 · Editar acceso con verificación de versión lógica | `PUT {{authUrl}}/api/usuarios/gestion/{{organizacionId}}/{{demoUserId}}/membresia` | `authUrl`, `demoUserId`, `globalAccessToken`, `organizacionId`, `permisosAnteriores`, `membresiaVersion` | HTTP 204 |
| 20.10 · Admin Empresa no consulta auditoría propia | `POST {{authUrl}}/api/organizaciones/{{organizacionId}}/auditoria` | `adminEmpresaToken`, `authUrl`, `organizacionId` | HTTP 403 |

## 21 · Activación administrativa y contraseña

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 21.01 · Cambiar contraseña propia (requiere JWT actual) | `POST {{authUrl}}/api/auth/password/change` | `authUrl`, `passwordActual`, `passwordNueva` | Contraseña actualizada |
| 21.02 · Catálogo geográfico por país | `GET {{authUrl}}/api/catalogos/geografia/CO` | `authUrl` | Ver script |
| 21.03 · Recuperación deshabilitada (403) [correo deshabilitado: 403] | `POST {{authUrl}}/api/auth/email/recuperacion/solicitar` | `adminEmail`, `authUrl` | Correo deshabilitado: HTTP 403 |

## 22 · Estado empresarial individual y masivo (MANUAL, solo validación)

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 22.01 · Consultar impacto de desactivación | `POST {{authUrl}}/api/organizaciones/estado/impacto` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 22.02 · Desactivar lote confirmado | `POST {{authUrl}}/api/organizaciones/estado/lote` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 22.03 · Consultar impacto de reactivación | `POST {{authUrl}}/api/organizaciones/estado/impacto` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 22.04 · Reactivar lote confirmado | `POST {{authUrl}}/api/organizaciones/estado/lote` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |

## 23 · Regresión aislada — 01 · Negativas 401 / 403

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 23.01 · Auth POST roles sin JWT -> 401 | `POST {{authUrl}}/api/roles` | `authUrl` | HTTP 401 |
| 23.02 · Clientes POST personas/listar sin JWT -> 401 | `POST {{clientesUrl}}/api/personas/listar` | `clientesUrl` | HTTP 401 |
| 23.03 · Cobros POST cobros/listar JWT malformado -> 401 | `POST {{cobrosUrl}}/api/cobros/listar` | `cobrosUrl` | HTTP 401 |
| 23.04 · Operador A no puede listar roles -> 403 | `POST {{authUrl}}/api/roles` | `authUrl`, `operadorToken` | HTTP 403 |
| 23.05 · Operador A no puede listar organizaciones globales -> 403 | `POST {{authUrl}}/api/organizaciones/listar` | `authUrl`, `operadorToken` | HTTP 403 |

## 24 · Regresión aislada — 02 · Aislamiento POST Personas

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 24.01 · Administrador A lista personas A -> 200 | `POST {{clientesUrl}}/api/personas/listar` | `adminEmpresaToken`, `clientesUrl` | HTTP 200; Pagina y registros |
| 24.02 · Operador A lista personas autorizadas -> 200 | `POST {{clientesUrl}}/api/personas/listar` | `clientesUrl`, `operadorToken` | HTTP 200; Pagina y registros |
| 24.03 · Organización B consulta persona B y captura documento -> 200 | `GET {{clientesUrl}}/api/personas/{{personaBId}}` | `clientesUrl`, `orgBToken`, `personaBId` | HTTP 200; Coincide persona B → `__auditDocumentoB` |
| 24.04 · Organización B filtra su documento (POST) -> 200 con registro | `POST {{clientesUrl}}/api/personas/listar` | `__auditDocumentoB`, `clientesUrl`, `orgBToken` | HTTP 200; Pagina y registros; Registro esperado en su organizacion |
| 24.05 · Administrador A filtra documento B (POST) -> 200 vacío | `POST {{clientesUrl}}/api/personas/listar` | `__auditDocumentoB`, `adminEmpresaToken`, `clientesUrl` | HTTP 200; Pagina y registros; Ningun registro de otra empresa |
| 24.06 · Administrador A no consulta persona B -> 404 | `GET {{clientesUrl}}/api/personas/{{personaBId}}` | `adminEmpresaToken`, `clientesUrl`, `personaBId` | HTTP 404 |
| 24.07 · Organización B no consulta persona A -> 404 | `GET {{clientesUrl}}/api/personas/{{personaId}}` | `clientesUrl`, `orgBToken`, `personaId` | HTTP 404 |

## 25 · Regresión aislada — 03 · Aislamiento POST Cobros y validaciones

| Request | HTTP / route | Input variables | Test assertions / captured values |
|---|---|---|---|
| 25.01 · Administrador A lista cobros suyos (POST) -> 200 | `POST {{cobrosUrl}}/api/cobros/listar` | `adminEmpresaToken`, `cobrosUrl`, `empresaId` | HTTP 200; Pagina y registros; Registro esperado en su organizacion |
| 25.02 · Organización B lista cobros de persona A (POST) -> 200 vacío | `POST {{cobrosUrl}}/api/cobros/listar` | `cobrosUrl`, `empresaId`, `orgBToken` | HTTP 200; Pagina y registros; Ningun registro de otra empresa |
| 25.03 · Organización B no consulta cobro A -> 404 | `GET {{cobrosUrl}}/api/cobros/{{cobroEmpresaId}}` | `cobroEmpresaId`, `cobrosUrl`, `orgBToken` | HTTP 404 |
| 25.04 · Cobros POST tamaño de página 101 -> 400 | `POST {{cobrosUrl}}/api/cobros/listar` | `adminEmpresaToken`, `cobrosUrl` | HTTP 400 |
| 25.05 · Clientes POST ordenar por campo no permitido -> 400 | `POST {{clientesUrl}}/api/personas/listar` | `adminEmpresaToken`, `clientesUrl` | HTTP 400 |

## E1-P2 — Concurrencia administrativa

Antes de 15.04 consulta 15.03; antes de 20.03, 20.04, 20.06, 20.07 y 20.09 consulta 20.01. Filtra por organización y usuario y copia `membresiaVersion` de la fila exacta; para 20.06/20.07 copia `version` en `usuarioVersion`. Para 20.09 copia también los valores anteriores reales. Repite la lectura antes de cada escritura; no actualices automáticamente el token de un borrador. Para comprobar conflicto, conserva el token anterior, efectúa un cambio autorizado y envía la solicitud anterior en una copia con aserción 409. Confirma que la primera escritura y su auditoría se conservan. Solo bases aisladas. La colección conserva 207 solicitudes. Las pruebas manuales de administración se pueden realizar desde Angular en vez de duplicarlas aquí.
