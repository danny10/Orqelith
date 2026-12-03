# Postman execution guide and request index

[Español](TESTING-GUIDE.es.md) · [Setup](../docs/SETUP.md) · [Testing results](../docs/TESTING.md)

## 1. Before importing

Complete [setup](../docs/SETUP.md), create the first Global Administrator and start the APIs. Use isolated TRAMAVIREL test databases only. The collection contains 115 requests in 22 folders to verify API contracts, authentication, authorization, tenant isolation, financial operations, concurrency and error handling. The manual run confirmed 112 applicable requests; 3 initial MFA setup requests did not apply. The sample environment has 105 alphabetically ordered variables. Follow the documented prerequisites and order rather than Run all.

1. In Postman Desktop choose Import, select `postman/Orqelith.postman_collection.json` and `postman/Orqelith.postman_environment.example.json`, then select the imported environment. Do not replace your private working environment.
2. Enter private local values in Environments. Set `confirmarValidacion` to `BD_AISLADA_VERIFICADA` only after independently confirming all three isolated SQL destinations. The collection restricts localhost ports 5101–5103; this is not proof of actual SQL identity. Disable or clear the cookie jar for bearer tests, use cookies only for their separate transport scenario.
3. Select one request, check Authorization, Params and Body, Send, then Test Results. The request index lists every request and its variables/assertions. Stop for unresolved variables. Verify actual response before using captured IDs or tokens. Never invent resource GUIDs.

## 2. Initial values

- `adminEmail`, `adminPassword`: your chosen bootstrap credentials; no default. `adminCodigoMfa`: current TOTP after MFA activation, never the TOTP secret.
- `organizacionNombre`, `organizacionNIT`, `organizacionBNIT`: unique fictional organization A/B names/identifiers. `adminEmpresaEmail`, `adminEmpresaPassword`, `adminEmpresaDocumento`; B equivalents `adminEmpresaBEmail`, `adminEmpresaBPassword`, `adminEmpresaBDocumento`; `demoUserEmail`, `demoUserPassword`, `demoUserDocumento`: unique new test accounts and fictional documents. Strong passwords: minimum 12 chars, four distinct, upper/lowercase, digit and symbol. `adminEmpresaNewPassword`, `demoUserNewPassword`: distinct replacement passwords. `adminEmpresaCodigoMfa`: code from that user's own authenticator.
- `personalEmail`, `personalPassword`, `personalNewPassword`, `personalDocumento`: a separate personal account. `runSuffix`: short unique alphanumeric code. `fechaVencimiento`: future due date.
- `authUrl`, `clientesUrl`, `cobrosUrl`: localhost ports 5101, 5102, 5103. Start with empty tokens/IDs/versions. Global login/context saves `globalAccessToken`; business uses `accessToken`; A creation captures `organizacionId`, context captures `data.contextId` as `contextoId`; customer/charge creations save `personaId`, `empresaId`, `cobroId`. Branch creation/list capture `sucursalId` and versions. Administrative provisioning captures `adminEmpresaUserId` and `demoUserId`. Rule creation captures code/version; request creation generates a GUID and captures version. Preserve `solicitudId` only for replay. Do not use stale versions except in explicit negative tests.

## 3. Scenario order (do not Run all)

| Group | Preparation and execution |
|---|---|
| 00–02 | Three readiness checks. Global: 01.01–01.04 only for initial MFA; use 01.04 if already enabled. 01.08 lists sessions. Create A with 02.01 and enter with 02.03. |
| 03–04 | Person and company creation capture versions; run requests in index order. 03.01a requires the canonical document identity migration. Subsequent reads verify preserved versions, balances and persisted data. Payment replay precedes the final balance check. |
| 05–08 | Provision and change initial passwords for both business accounts; enroll Company Admin MFA once; relogin and establish both contexts. Create fresh branch 06.02 and assign once 06.05 with null version; 06.06 verifies membership. Catalog, pause, check admission, fresh version and resume; rule and two distinct reviewer decisions. |
| 09 | Global leaves A via 09.01; run 15.08 and 15.10 immediately; create personal account, change initial password, login, create/edit/read own space. Restore the exact context of the next request only if necessary. |
| 11–12 | Authorization negatives and restricted charge reference; create B, enter via 12.02, create B person and charge. Creation captures document and RowVersion. Maintain independent valid A/B sessions. |
| 15, 18, 23, 24, 25 | Administrative detail/edit; negative cases and cross-tenant write, list and lookup isolation with valid independent A/B sessions. |
| 19, 17 | Global MFA disable denial; cookie login, refresh and logout. Use fresh TOTP codes. |
| 20 | Membership/account batches and access edits. Read the current user and membership versions before each mutation. |
| 22 | Impact, suspension, Operator revocation and A/B reactivation. Read each organization `datos.rowVersion` via 15.01 and a temporary B read without scripts. |
| 13 | Last: refresh, disabled-mail recovery and owned-session revocation. Close all sessions only at the end. |

Return to A using 02.03 with A's actual `organizacionId` and a valid Global token. Do not re-enroll existing MFA. Manual reuses of requests are not counted as new definitions; necessary repeats (login, context or version reads) are still HTTP calls. Groups 13–25 are independent, not a single runner. Before 13.07 use 01.08 with the session owner's token. Before 22.02 verify a valid Operator A JWT, two fictional active organizations and current versions; 16.02 verifies revocation before 22.03–22.04. Check results and restore isolated fixture state. Enabled mail and real timing limits require separate live scenarios; a disabled-flow 403 does not prove them.

### Versions and sessions for the final scenarios

- 20.03 uses `membresiaVersion` of the Operator's A membership; 20.04 uses the new B membership version. For 20.06 and 20.07 reread 20.01 and copy the user's `version` into `usuarioVersion`. In 20.09 reread A membership and use `membresiaVersion` and `permisosAnteriores` (CSV). Never copy another account's versions.
- For 22.01/22.02, `organizacionId` is A and `estadoOrgIdB` is `organizacionBId`. Use each organization's `datos.rowVersion` in `estadoOrgVersionA` and `estadoOrgVersionB`. To read B, temporarily duplicate 15.01, use `{{organizacionBId}}` in the URL and remove scripts to avoid overwriting A variables. 22.02 captures fresh versions for 22.03/22.04. Verify both organizations end active.
- Before suspension, restore a valid Operator session with 05.11 and 05.12; verify validity before 22.02. Run 16.02 without renewing that token. A 401 with an already expired JWT does not demonstrate revocation.
- For 13.07 select `sesionId` of a different active owned session obtained via 01.08; do not assume the oldest session is necessarily different from the current client. 13.09 must be last. After a context switch or refresh rotation, use newly captured tokens.

## 4. Results and recovery

Green Test Results means the current assertion passed, not complete business coverage. Keep only sanitized evidence (request number, status, verified environment and non-sensitive error). Do not blindly repeat financial writes; an idempotent retry uses exactly the original body and key, a new charge uses a new key. Reauthenticate after revocation and select correct context. Clear private environment and cookies after testing; never export filled values. See [route matrix](../docs/API-ROUTES.md), [testing](../docs/TESTING.md) and [troubleshooting](../docs/SETUP.md#9-troubleshooting-and-security).

## Concurrency regression

After `03.05`, execute `03.05a` and `03.05c`; after `03.08`, execute `03.08b` and `03.08d`; after `04.17`, execute `04.17a` and `04.17c`. Do not reread the resource between capturing its old version and the stale write attempt. PATCH requests capture new versions only after success; negative requests do not overwrite them. `18.04` sends the actual current B person version (`personaBRowVersion`) to verify isolation 404 rather than validation 400. See [contract and tests](../docs/API.md).

## Customer, charge and isolation regression

1. With Global in A and valid synthetic A accounts, run group 03 and 04 requests in index order. Preserve A IDs and RowVersion. Use 03.05c, 03.08d and 04.17c as post-conflict reads; 04.10/04.12 and 07.03 check balances, history and reconciliation. Do not repeat uncertain writes with new keys.
2. Create B using 12.01, 12.02, 12.03 and 12.05. 12.03 captures `personaBId`, `personaBRowVersion` and `__auditDocumentoB`; 12.05 captures `cobroBId`. Preserve A's `personaId`, `empresaId` and `cobroEmpresaId`. Verify distinct A/B and pending B charge. Maintain independent valid JWTs for A and B (Global in B; Company Admin A). Never substitute B token for A.
3. Run 18.04 and 18.07 with Company Admin A: both must return 404, not 400/401/403. Use current B version and fictional data. Run 24.01, 24.04–24.06, 25.01–25.03 for positive and negative list/search by the relevant organization. If tokens expire, reauthenticate and restore the exact context with 01.04/12.02 for Global in B, 01.04/02.03 for Global in A, or 05.09/05.10 for Company Admin A; preserve fixture IDs. SQL and Playwright complement full regression.

## SignalR verification

1. Start the three APIs and open the [local HTML test client](../tools/Orqelith_SignalR_Prueba_Visual.html). Select Clientes (5102) or Cobros (5103).
2. Authenticate separate test sessions: Company Administrator A (`05.09` and `05.10`), an authorized operator in A and an authorized account in B using the request index. Connect with current JWTs without sharing them or writing them to files.
3. Generate an authorized change in A (for example `04.01`); authorized recipients in A receive `entity.changed` and B receives no A notification.
4. In the operator panel, Consult session invokes `GetMySessionId()` on the hub. With that `sid`, create a temporary `DELETE {{authUrl}}/api/auth/sessions/{sid}` request (replace `{sid}` with the actual synthetic session identifier), with no body and Authorization Bearer from the **Operator who owns the session**; do not use `globalAccessToken`. Before revoking, verify that this JWT returns 204 from `GET {{authUrl}}/api/auth/session/validate`. Execute DELETE and expect HTTP 204 and connection closure; check that `GET {{authUrl}}/api/auth/session/validate` with the revoked JWT returns 401 and that a subsequent change reaches neither that connection nor B. Do not reconnect the revoked operator or modify original collection request 13.07.
5. The HTML client is local development only. JWTs travel with the connection; never log or screenshot them. See [API](../docs/API.md) for the protocol and limitations. Cross-tenant delivery or delivery after confirmed revocation requires investigation.


## Coverage and validation

The 115-request collection covers representative HTTP scenarios for Auth, Clientes and Cobros. The [request index](#request-index) lists its methods, routes and assertions. SQL, xUnit, Vitest and Playwright complement coverage. Unexecuted scenarios are not counted as passed.

## Request index

Exact Persons, Companies and Charges reads use POST `/buscar` with `id`; `data` is an array, not an object. Edits use PATCH with RowVersion. Workflow, structure and personal account lists use POST `/listar`; audit uses POST `/api/organizaciones/auditoria/listar` with optional `organizacionId`. Operator and Consulta cannot list or search customers. The collection contains 115 requests for Auth, Clientes and Cobros.


Labels match the importable requests. Do not run all groups sequentially. Full bodies, headers, tests and authentication are in the importable JSON. Capture columns reflect script declarations, not observed outcomes.

## Idempotency

In an isolated organization and database, run 04.01, 04.04 and 04.05 in that order with their prerequisites. 04.05 checks an idempotent partial-payment replay; keep the same key and body. 04.09 and 04.11 check full payment and its replay. UUID representation variants and invalid keys are covered by xUnit and isolated SQL validation. If a write outcome is uncertain, do not regenerate its key or blindly retry creation.

## 00 · Disponibilidad

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 00.04 · Auth readiness SQL | `GET {{authUrl}}/health/ready` | `authUrl` | HTTP 200 |
| 00.05 · Clientes readiness SQL y Auth | `GET {{clientesUrl}}/health/ready` | `clientesUrl` | HTTP 200 |
| 00.06 · Cobros readiness y dependencias | `GET {{cobrosUrl}}/health/ready` | `cobrosUrl` | HTTP 200 |

## 01 · Primer Global y MFA

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 01.01 · 01 Login Global inicial (MFA aún no activa) | `POST {{authUrl}}/api/auth/login` | `adminEmail`, `adminPassword`, `authUrl` | Login 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `globalUserId`, `refreshToken` |
| 01.02 · Preparar autenticador (solo si NO está activo) | `POST {{authUrl}}/api/auth/mfa/setup` | `adminPassword`, `authUrl`, `globalAccessToken` | HTTP 200 |
| 01.03 · Activar MFA (solo una vez) | `POST {{authUrl}}/api/auth/mfa/enable` | `adminCodigoMfa`, `authUrl`, `globalAccessToken` | HTTP 204 |
| 01.04 · 04 Login Global con TOTP vigente | `POST {{authUrl}}/api/auth/login` | `adminCodigoMfa`, `adminEmail`, `adminPassword`, `authUrl` | Login 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `globalUserId`, `refreshToken` |
| 01.08 · Listar sesiones propias | `POST {{authUrl}}/api/auth/sessions` | `authUrl`, `globalAccessToken` | HTTP 200 |

## 02 · Organizaciones y contexto (flujo principal)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 02.01 · Crear organización y administradores | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaDocumento`, `adminEmpresaEmail`, `adminEmpresaPassword`, `authUrl`, `globalAccessToken`, `organizacionNIT`, `organizacionNombre` | HTTP 201 → `adminEmpresaUserId`, `organizacionId` |
| 02.03 · Ingresar como Global (rota contexto) | `POST {{authUrl}}/api/auth/contexto/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |

## 03 · Clientes: Personas y Empresas

| Request | HTTP / route | Input variables | Assertions / captures |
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

| Request | HTTP / route | Input variables | Assertions / captures |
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

| Request | HTTP / route | Input variables | Assertions / captures |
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

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 06.02 · Crear sucursal de prueba | `POST {{authUrl}}/api/estructura/unidades` | `authUrl`, `contextoId`, `globalAccessToken`, `organizacionId`, `runSuffix` | HTTP 201 → `sucursalId`, `sucursalVersion` |
| 06.05 · Asignar operador a sucursal recién creada | `PATCH {{authUrl}}/api/estructura/sucursales/{{sucursalId}}/asignaciones/{{demoUserId}}` | `authUrl`, `contextoId`, `demoUserId`, `globalAccessToken`, `organizacionId`, `sucursalId` | HTTP 204 |
| 06.06 · Operador lista sucursales propias | `POST {{authUrl}}/api/estructura/sucursales/propias/listar` | `authUrl`, `operadorToken` | HTTP 200; Sucursal asignada visible para Operador |

## 07 · Módulos y conciliación (Global en A)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 07.01 · Catálogo y versiones | `GET {{authUrl}}/api/modulos/actual` | `authUrl`, `globalAccessToken` | HTTP 200 → `contextoId`, `moduloVersion` |
| 07.03 · Conciliación del cobro de A | `GET {{cobrosUrl}}/api/cobros/{{cobroId}}/conciliacion` | `cobroId`, `cobrosUrl`, `globalAccessToken` | HTTP 200 |
| 07.04 · Pausar altas de Cobros | `PATCH {{authUrl}}/api/modulos/cobros/admision` | `authUrl`, `contextoId`, `globalAccessToken`, `moduloVersion`, `organizacionId` | HTTP 204 |
| 07.05 · Admisión durante pausa | `GET {{authUrl}}/api/modulos/admision/cobros` | `authUrl`, `globalAccessToken` | HTTP 409 |
| 07.06 · Catálogo y versiones | `GET {{authUrl}}/api/modulos/actual` | `authUrl`, `globalAccessToken` | HTTP 200 → `contextoId`, `moduloVersion` |
| 07.07 · Reanudar altas de Cobros | `PATCH {{authUrl}}/api/modulos/cobros/admision` | `authUrl`, `contextoId`, `globalAccessToken`, `moduloVersion`, `organizacionId` | HTTP 204 |
| 07.08 · Admisión tras reanudar | `GET {{authUrl}}/api/modulos/admision/cobros` | `authUrl`, `globalAccessToken` | HTTP 204 |

## 08 · Flujos de aprobación (Global en A; tres cuentas distintas)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 08.03 · Guardar regla de dos etapas | `POST {{authUrl}}/api/flujos/reglas` | `adminEmpresaUserId`, `authUrl`, `contextoId`, `demoUserId`, `globalAccessToken`, `organizacionId`, `runSuffix` | HTTP 201 → `reglaCodigo`, `reglaVersion` |
| 08.04 · Crear solicitud | `POST {{authUrl}}/api/flujos/solicitudes` | `authUrl`, `contextoId`, `globalAccessToken`, `organizacionId`, `reglaCodigo`, `reglaVersion`, `solicitudId` | HTTP 200 → `solicitudId`, `solicitudVersion` |
| 08.06 · Aprobar etapa 1 (sesión responsable 1) | `PUT {{authUrl}}/api/flujos/solicitudes/{{solicitudId}}/decision` | `adminEmpresaToken`, `authUrl`, `organizacionId`, `responsable1Contexto`, `solicitudId`, `solicitudVersion` | HTTP 200 → `solicitudVersion` |
| 08.07 · Aprobar etapa 2 (sesión responsable 2) | `PUT {{authUrl}}/api/flujos/solicitudes/{{solicitudId}}/decision` | `authUrl`, `operadorToken`, `organizacionId`, `responsable2Contexto`, `solicitudId`, `solicitudVersion` | HTTP 200 → `solicitudVersion` |

## 09 · Cuenta personal (Global sin contexto; sesión personal separada)

| Request | HTTP / route | Input variables | Assertions / captures |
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

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 11.01 · /usuarios/me sin JWT → 401 esperado | `GET {{authUrl}}/api/usuarios/me` | `authUrl` | HTTP 401 |
| 11.06 · Operador no puede leer persona de su organización → 403 | `POST {{clientesUrl}}/api/personas/buscar` | `clientesUrl`, `operadorToken`, `personaId` | HTTP 403 |
| 11.06a · Operador obtiene referencia reducida de cobro | `GET {{clientesUrl}}/api/personas/{{personaId}}/cobro` | `clientesUrl`, `operadorToken`, `personaId` | HTTP 200; Referencia del cliente solicitado |
| 11.07 · Admin Empresa no puede crear organización → 403 | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaDocumento`, `adminEmpresaEmail`, `adminEmpresaPassword`, `adminEmpresaToken`, `authUrl`, `organizacionNIT` | HTTP 403 |

## 12 · Aislamiento entre dos organizaciones (MANUAL)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 12.01 · Crear organización B con administrador | `POST {{authUrl}}/api/organizaciones` | `adminEmpresaBDocumento`, `adminEmpresaBEmail`, `adminEmpresaBPassword`, `authUrl`, `globalAccessToken`, `organizacionBNIT` | HTTP 201 → `organizacionBId` |
| 12.02 · Global ingresa a B (invalida contexto anterior) | `POST {{authUrl}}/api/auth/contexto/{{organizacionBId}}` | `authUrl`, `globalAccessToken`, `organizacionBId` | HTTP 200 → `accessToken`, `contextoId`, `globalAccessToken`, `globalRefreshToken`, `orgBToken`, `refreshToken` |
| 12.03 · Crear persona solo de organización B | `POST {{clientesUrl}}/api/personas` | `clientesUrl`, `orgBToken` | HTTP 201; Version Persona B; Documento B capturado → `__auditDocumentoB`, `personaBId`, `personaBRowVersion` |
| 12.05 · Crear cobro B | `POST {{cobrosUrl}}/api/cobros` | `accessToken`, `cobroBCreateKey`, `cobrosUrl`, `fechaVencimiento`, `personaBId` | Cobro individual 201; Datos devueltos → `cobroBCreateKey`, `cobroBId` |

## 13 · Seguridad de cuenta: sesiones, correo y recuperación (MANUAL)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 13.02 · Refresh token de contexto (rotación) | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `refreshToken` | HTTP 200 → `accessToken`, `globalAccessToken`, `globalRefreshToken`, `orgContextToken`, `refreshToken` |
| 13.05 · Solicitar recuperación de contraseña [correo deshabilitado: 403] | `POST {{authUrl}}/api/auth/email/recuperacion/solicitar` | `adminEmail`, `authUrl` | Correo deshabilitado: HTTP 403 |
| 13.07 · Revocar una sesión propia | `DELETE {{authUrl}}/api/auth/sessions/{{sesionId}}` | `authUrl`, `globalAccessToken`, `sesionId` | HTTP 204 |
| 13.09 · Cerrar todas las sesiones | `POST {{authUrl}}/api/auth/logout-all` | `authUrl`, `globalAccessToken` | HTTP 204 |

## 15 · Organizaciones: administración y seguridad (MANUAL)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 15.01 · Detalle administrativo / captura RowVersion | `GET {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 → `orgData`, `rowVersion` |
| 15.02 · Actualizar ficha (concurrencia optimista) | `PATCH {{authUrl}}/api/organizaciones/{{organizacionId}}` | `authUrl`, `globalAccessToken`, `organizacionId`, `organizacionNombre`, `rowVersion` | HTTP 200 → `rowVersion` |
| 15.06 · Auditoría filtrada | `POST {{authUrl}}/api/organizaciones/auditoria/listar` | `authUrl`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 15.13 · Operador intenta consultar otra empresa: 404 | `GET {{authUrl}}/api/organizaciones/{{organizacionBId}}` | `authUrl`, `operadorToken`, `organizacionBId` | HTTP 404 |
| 15.14 · Registro público cerrado: 403 | `POST {{authUrl}}/api/auth/register` | `authUrl`, `demoUserEmail`, `demoUserPassword` | HTTP 403 |

## 17 · Browser cookie transport (MANUAL, same origin / local Development)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 17.01 · Browser login — cookie jar enabled | `POST {{authUrl}}/api/auth/login` | `adminCodigoMfa`, `adminEmail`, `adminPassword`, `authUrl`, `browserHandle` | HTTP 200 → `browserAccessToken`, `browserHandle` |
| 17.02 · Browser refresh — no body credential | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 200 → `browserAccessToken` |
| 17.05 · Reject foreign origin | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 403 |
| 17.06 · Browser logout | `POST {{authUrl}}/api/auth/logout` | `authUrl`, `browserAccessToken`, `browserHandle` | HTTP 204 |
| 17.07 · Reject refresh after logout | `POST {{authUrl}}/api/auth/refresh` | `authUrl`, `browserHandle` | HTTP 401 |

## 18 · Seguridad reforzada (MANUAL, solo local)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 18.04 · Admin A no modifica persona B | `PATCH {{clientesUrl}}/api/personas/{{personaBId}}` | `adminEmpresaToken`, `clientesUrl`, `personaBId`, `personaBRowVersion` | Estado esperado [404] |
| 18.07 · Admin A no abona cobro B | `POST {{cobrosUrl}}/api/cobros/{{cobroBId}}/abonos` | `adminEmpresaToken`, `cobroBId`, `cobrosUrl` | Estado esperado [404] |

## 19 · Regresión de seguridad (MANUAL, no ejecutar como runner)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 19.05 · Global no puede desactivar MFA | `POST {{authUrl}}/api/auth/mfa/disable` | `adminCodigoMfa`, `adminPassword`, `authUrl`, `globalAccessToken` | HTTP 403 |

## 20 · Gestión empresarial nueva — ejecutar manualmente en validación

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 20.01 · Listar usuarios por membresía | `POST {{authUrl}}/api/usuarios/gestion/listar` | `authUrl`, `globalAccessToken` | HTTP 200 |
| 20.03 · Asignar membresía (selección explícita) | `POST {{authUrl}}/api/usuarios/gestion/membresias/lote` | `authUrl`, `demoUserId`, `globalAccessToken`, `membresiaVersion`, `organizacionBId`, `organizacionId` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.04 · Desactivar membresía | `POST {{authUrl}}/api/usuarios/gestion/membresias/lote` | `authUrl`, `demoUserId`, `globalAccessToken`, `membresiaVersion`, `organizacionBId` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.06 · Desactivar cuenta completa (Global) | `POST {{authUrl}}/api/usuarios/gestion/cuentas/estado` | `authUrl`, `demoUserId`, `globalAccessToken`, `usuarioVersion` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.07 · Reactivar cuenta completa (Global) | `POST {{authUrl}}/api/usuarios/gestion/cuentas/estado` | `authUrl`, `demoUserId`, `globalAccessToken`, `usuarioVersion` | HTTP 200 con resumen; Cambio efectivo del fixture, no omitido |
| 20.09 · Editar acceso con verificación de versión lógica | `PATCH {{authUrl}}/api/usuarios/gestion/{{organizacionId}}/{{demoUserId}}/membresia` | `authUrl`, `demoUserId`, `globalAccessToken`, `membresiaVersion`, `organizacionId`, `permisosAnteriores` | HTTP 204 |
| 20.10 · Admin Empresa no consulta auditoría propia | `POST {{authUrl}}/api/organizaciones/auditoria/listar` | `adminEmpresaToken`, `authUrl`, `organizacionId` | HTTP 403 |

## 22 · Estado empresarial individual y masivo (MANUAL, solo validación)

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 22.01 · Consultar impacto de desactivación | `POST {{authUrl}}/api/organizaciones/estado/impacto` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 22.02 · Desactivar lote confirmado | `POST {{authUrl}}/api/organizaciones/estado/lote` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200; Dos organizaciones distintas cambiadas |
| 16.02 · Validar sesión operador revocada | `GET {{authUrl}}/api/auth/session/validate` | `authUrl`, `operadorToken` | HTTP 401 |
| 22.03 · Consultar impacto de reactivación | `POST {{authUrl}}/api/organizaciones/estado/impacto` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200 |
| 22.04 · Reactivar lote confirmado | `POST {{authUrl}}/api/organizaciones/estado/lote` | `authUrl`, `estadoOrgIdB`, `estadoOrgVersionA`, `estadoOrgVersionB`, `globalAccessToken`, `organizacionId` | HTTP 200; Dos organizaciones distintas cambiadas |

## 23 · Regresión aislada — 01 · Negativas 401 / 403

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 23.02 · Clientes POST personas/listar sin JWT -> 401 | `POST {{clientesUrl}}/api/personas/listar` | `clientesUrl` | HTTP 401 |
| 23.03 · Cobros POST cobros/listar JWT malformado -> 401 | `POST {{cobrosUrl}}/api/cobros/listar` | `cobrosUrl` | HTTP 401 |

## 24 · Regresión aislada — 02 · Aislamiento POST Personas

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 24.01 · Administrador A lista personas A -> 200 | `POST {{clientesUrl}}/api/personas/listar` | `adminEmpresaToken`, `clientesUrl` | HTTP 200; Pagina y registros; Persona A visible |
| 24.04 · Organización B filtra su documento (POST) -> 200 con registro | `POST {{clientesUrl}}/api/personas/listar` | `__auditDocumentoB`, `clientesUrl`, `orgBToken` | HTTP 200; Pagina y registros; Registro esperado en su organizacion |
| 24.05 · Administrador A filtra documento B (POST) -> 200 vacío | `POST {{clientesUrl}}/api/personas/listar` | `__auditDocumentoB`, `adminEmpresaToken`, `clientesUrl` | HTTP 200; Pagina y registros; Ningun registro de otra empresa |
| 24.06 · Administrador A no consulta persona B -> 404 | `POST {{clientesUrl}}/api/personas/buscar` | `adminEmpresaToken`, `clientesUrl`, `personaBId` | HTTP 404 |

## 25 · Regresión aislada — 03 · Aislamiento POST Cobros y validaciones

| Request | HTTP / route | Input variables | Assertions / captures |
|---|---|---|---|
| 25.01 · Administrador A lista cobros suyos (POST) -> 200 | `POST {{cobrosUrl}}/api/cobros/listar` | `adminEmpresaToken`, `cobrosUrl`, `empresaId` | HTTP 200; Pagina y registros; Registro esperado en su organizacion |
| 25.02 · Organización B lista cobros de persona A (POST) -> 200 vacío | `POST {{cobrosUrl}}/api/cobros/listar` | `cobrosUrl`, `empresaId`, `orgBToken` | HTTP 200; Pagina y registros; Ningun registro de otra empresa |
| 25.03 · Organización B no consulta cobro A -> 404 | `POST {{cobrosUrl}}/api/cobros/buscar` | `cobroEmpresaId`, `cobrosUrl`, `orgBToken` | HTTP 404 |

## Administrative concurrency

Before 20.03, 20.04, 20.06, 20.07 and 20.09 use 20.01 with the exact organization and user and copy `membresiaVersion` or `version` into `usuarioVersion` as required; reread after every write. Do not grant `clientes.read` to Operator in 05.01 or 20.09. For administrative conflicts and field variants, see xUnit/SQL coverage in the testing guide. 03.01a requires the canonical document identity migration. Do not run the entire collection.
