# Postman guide — fresh installation and testing

[Español](POSTMAN.es.md) · [Index](INDEX.md) · [Setup](SETUP.md) · [Request index](../postman/TESTING-GUIDE.md)

## 1. Before importing

Complete the [fresh setup](SETUP.md): SQL variables, migrations, first Global offline bootstrap and API startup. Use **isolated databases only**, never original or production data. The collection contains 197 requests. New requests have not been run in this review; legacy advanced scenarios require preparation and review before each Send. Never run the whole collection.

1. In Postman Desktop choose Import, select `postman/Orqelith.postman_collection.json` and `postman/Orqelith.postman_environment.example.json`, then select the imported environment. Do not replace your private working environment.
2. Enter private local values in Environments. Set `confirmarValidacion` to `BD_AISLADA_VERIFICADA` only after independently confirming all three isolated SQL destinations. The collection restricts localhost ports 5101–5103; this is not proof of actual SQL identity. Disable or clear the cookie jar for bearer tests, use cookies only for their separate transport scenario.
3. Select one request, check Authorization, Params and Body, Send, then Test Results. The request index lists every request and its variables/assertions. Stop for unresolved variables. Verify actual response before using captured IDs or tokens. Never invent resource GUIDs.

## 2. Initial values

- `adminEmail`, `adminPassword`: your chosen bootstrap credentials; no default. `adminCodigoMfa`: current TOTP after MFA activation, never the TOTP secret.
- `organizacionNombre`, `organizacionNIT`, `organizacionBNIT`: unique fictional organization A/B names/identifiers. `adminEmpresaEmail`, `adminEmpresaPassword`, `adminEmpresaDocumento`; B equivalents `adminEmpresaBEmail`, `adminEmpresaBPassword`, `adminEmpresaBDocumento`; `demoUserEmail`, `demoUserPassword`, `demoUserDocumento`: unique new test accounts and fictional documents. Strong passwords: minimum 12 chars, four distinct, upper/lowercase, digit and symbol. `adminEmpresaNewPassword`, `demoUserNewPassword`: distinct replacement passwords. `adminEmpresaCodigoMfa`: code from that user's own authenticator.
- `personalEmail`, `personalPassword`, `personalNewPassword`, `personalDocumento`: a separate personal account. `runSuffix`: short unique alphanumeric code. `fechaVencimiento`: future due date. `recoveryNewPassword`: fictional strong value for negative test only.
- `authUrl`, `clientesUrl`, `cobrosUrl`: localhost ports 5101, 5102, 5103. Start with empty tokens/IDs/versions. Global login/context saves `globalAccessToken`; business uses `accessToken`; A creation captures `organizacionId`, context captures `data.contextId` as `contextoId`; customer/charge creations save `personaId`, `empresaId`, `cobroId`. Branch creation/list capture `sucursalId` and versions. Administrative provisioning captures `adminEmpresaUserId` and `demoUserId`. Rule creation captures code/version; request creation generates a GUID and captures version. Preserve `solicitudId` only for replay. Do not use stale versions except in explicit negative tests.

## 3. Order from the first Global administrator

| Stage | Action | Expected |
|---|---|---|
| 00 | Six health/readiness checks | 200 |
| 01.01 | First Global login, MFA not yet enabled | 200, tokens saved |
| 01.02 | MFA setup; enter returned secret into authenticator only | 200 |
| 01.03 | Set current `adminCodigoMfa`, enable | 204, sessions revoked |
| 01.04–01.08 | Login with fresh TOTP, profile, roles and sessions | 200 |
| 02 | Create A using administrative activation, list, enter context, memberships/audit | 201/200 |
| 03–04 | Customers, charge, installment, payment; intentional idempotency repeats | 201/200, zero balance and expected negatives |
| 05 | Create operator; initial admin/operator logins, mandatory password changes, new logins, admin MFA and relogin, A context | 201/204/200 |
| 06 | Global A creates/edits branch, assigns operator, operator checks own assignments | 201/200/204 |
| 07 | Catalog, reconciliation, pause/resume charge admission; reread version before changes | 200/204, paused 409 |
| 08 | Global A requests; distinct eligible enterprise admin then operator approve | 200, new version per decision |
| 09 | Global exits A; provisions personal account; mandatory password change, own workspace, disable/enable; return to A | 200/201/204 |
| 10–11 | Session activity and permission negatives with valid tokens | 204 and assertion codes |
| 12 | Create B, B customers/charge, check isolation from A | 201/200/404 |
| 13–25 | Independent advanced scenarios: disabled mail, revocation, pagination, suspension, cookies, regressions | Prepare fresh contexts and versions first |

Advanced scenarios may revoke sessions, suspend accounts or change state. Log in again with appropriate context and reread detail to capture versions. Preserve `oldRowVersion` only for stale-version tests. For batch changes first inspect impact and select real IDs/versions from response. For session IDs inspect the current session list. A new Global session in B may be necessary to keep `orgBToken` valid independently of A; never reuse A's token for B. Browser transport uses its own handle/cookies. Disabled email flows reject calls; the confirmation route with an invalid token returns 401. Never generate email tokens from SQL. The advanced groups are not certified as an unattended fresh-install run.

## 4. Results and recovery

Green Test Results means the current assertion passed, not complete business coverage. Keep only sanitized evidence (request number, status, verified environment and non-sensitive error). Do not blindly repeat financial writes; an idempotent retry uses exactly the original body and key, a new charge uses a new key. Reauthenticate after revocation and select correct context. Clear private environment and cookies after testing; never export filled values. See [route matrix](API-ROUTES.md), [testing](TESTING.md) and [troubleshooting](TROUBLESHOOTING.md).
