# Postman guide — fresh installation and testing

[Español](POSTMAN.es.md) · [Index](../README.md#documentation) · [Setup](SETUP.md) · [Request index](../postman/TESTING-GUIDE.md)

## 1. Before importing

Complete [setup](SETUP.md), create the first Global Administrator and start the APIs. Use isolated TRAMAVIREL test databases only. The collection contains 115 requests in 22 folders to verify API contracts, authentication, authorization, tenant isolation, financial operations, concurrency and error handling. The manual run confirmed 112 applicable requests; 3 initial MFA setup requests did not apply. The sample environment has 105 alphabetically ordered variables. Follow the documented prerequisites and order rather than Run all.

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

Green Test Results means the current assertion passed, not complete business coverage. Keep only sanitized evidence (request number, status, verified environment and non-sensitive error). Do not blindly repeat financial writes; an idempotent retry uses exactly the original body and key, a new charge uses a new key. Reauthenticate after revocation and select correct context. Clear private environment and cookies after testing; never export filled values. See [route matrix](API-ROUTES.md), [testing](TESTING.md) and [troubleshooting](SETUP.md#9-troubleshooting-and-security).

## Concurrency regression

After `03.05`, execute `03.05a` and `03.05c`; after `03.08`, execute `03.08b` and `03.08d`; after `04.17`, execute `04.17a` and `04.17c`. Do not reread the resource between capturing its old version and the stale write attempt. PATCH requests capture new versions only after success; negative requests do not overwrite them. `18.04` sends the actual current B person version (`personaBRowVersion`) to verify isolation 404 rather than validation 400. See [contract and tests](API.md).

## Customer, charge and isolation regression

1. With Global in A and valid synthetic A accounts, run group 03 and 04 requests in index order. Preserve A IDs and RowVersion. Use 03.05c, 03.08d and 04.17c as post-conflict reads; 04.10/04.12 and 07.03 check balances, history and reconciliation. Do not repeat uncertain writes with new keys.
2. Create B using 12.01, 12.02, 12.03 and 12.05. 12.03 captures `personaBId`, `personaBRowVersion` and `__auditDocumentoB`; 12.05 captures `cobroBId`. Preserve A's `personaId`, `empresaId` and `cobroEmpresaId`. Verify distinct A/B and pending B charge. Maintain independent valid JWTs for A and B (Global in B; Company Admin A). Never substitute B token for A.
3. Run 18.04 and 18.07 with Company Admin A: both must return 404, not 400/401/403. Use current B version and fictional data. Run 24.01, 24.04–24.06, 25.01–25.03 for positive and negative list/search by the relevant organization. If tokens expire, reauthenticate and restore the exact context with 01.04/12.02 for Global in B, 01.04/02.03 for Global in A, or 05.09/05.10 for Company Admin A; preserve fixture IDs. SQL and Playwright complement full regression.

## SignalR verification

1. Start the three APIs and open the [local HTML test client](../tools/Orqelith_SignalR_Prueba_Visual.html). Select Clientes (5102) or Cobros (5103).
2. Authenticate separate test sessions: Company Administrator A (`05.09` and `05.10`), an authorized operator in A and an authorized account in B using the request index. Connect with current JWTs without sharing them or writing them to files.
3. Generate an authorized change in A (for example `04.01`); authorized recipients in A receive `entity.changed` and B receives no A notification.
4. In the operator panel, Consult session invokes `GetMySessionId()` on the hub. With that `sid`, create a temporary `DELETE {{authUrl}}/api/auth/sessions/{sid}` request (replace `{sid}` with the actual synthetic session identifier), with no body and Authorization Bearer from the **Operator who owns the session**; do not use `globalAccessToken`. Before revoking, verify that this JWT returns 204 from `GET {{authUrl}}/api/auth/session/validate`. Execute DELETE and expect HTTP 204 and connection closure; check that `GET {{authUrl}}/api/auth/session/validate` with the revoked JWT returns 401 and that a subsequent change reaches neither that connection nor B. Do not reconnect the revoked operator or modify original collection request 13.07.
5. The HTML client is local development only. JWTs travel with the connection; never log or screenshot them. See [API](API.md) for the protocol and limitations. Cross-tenant delivery or delivery after confirmed revocation requires investigation.


## Coverage and validation

The 115-request collection covers representative HTTP scenarios for Auth, Clientes and Cobros. The [request index](../postman/TESTING-GUIDE.md) lists its methods, routes and assertions. SQL, xUnit, Vitest and Playwright complement coverage. Unexecuted scenarios are not counted as passed.
