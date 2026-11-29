> **Current E1-R9 / E6 status (2026-11-29):** 12/12 blocks and 40/40 P01–P03 requests passed; 551/551 non-SQL automated tests. See [record and pending items](VALIDACION-E1-R9.md). C# formatting and clean E5 source Gitleaks scan passed; original installation updated, 34/34 migrations and local startup confirmed. Earlier figures are historical. Hosted CI, Git history scan, CodeQL, isolated SQL tests, clean install and production remain pending.

# Postman guide — fresh installation and testing

[Español](POSTMAN.es.md) · [Index](INDEX.md) · [Setup](SETUP.md) · [Request index](../postman/TESTING-GUIDE.md)

## 1. Before importing

Complete the [fresh setup](SETUP.md): SQL variables, migrations, first Global offline bootstrap and API startup. Use **isolated databases only**, never original or production data. The collection contains 207 requests. The 40 P01–P03 requests passed; the remaining requests are not credited in this campaign; legacy advanced scenarios require preparation and review before each Send. Never run the whole collection.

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

## E1-P1 concurrency regression

After `03.05`, execute `03.05a–c`; after `03.08`, execute `03.08a–d`; after `04.17`, execute `04.17a–c`. Do not reread the resource between capturing its old version and the stale write attempt. PUTs capture new versions only after success; negative requests do not overwrite them. `18.04` sends the actual current B person version (`personaBRowVersion`) to verify isolation 404 rather than validation 400. See [contract and tests](CONCURRENCY-COMMERCIAL.md).


## E1-R9 validation with existing accounts and databases (P01–P03)

This section records the accepted campaign, not a request to repeat it. For a future authorized run, use only the three verified isolated databases, existing accounts and fictional business data. Never Run all. Do not create databases or administrators to reproduce closure. Fresh setup above is a separate workflow.

1. Authenticate Global using 01.04, verify B and enter via 02.03. Verify admission for Clientes/Cobros; if paused, record original settings and temporarily resume only with authorization and reason. Admission 409 is not a RowVersion conflict. Restore original settings at the end.
2. P01: 03.01–03.08d including lettered requests, in order. P02: 04.01–04.18 including 04.17a–c. Check HTTP and Test Results; do not replay writes or regenerate idempotency keys. If Global context expires, 13.02 rotates the current context refresh token; if it fails, use 01.04 and 02.03 for B. Preserve IDs and versions. Exact inventory: [E1-R9 record](VALIDACION-E1-R9.md).
3. P03: preserve B references BEFORE changing `organizacionId` to A. Copy locally `organizacionId` to `organizacionBId`, `personaId` to `personaBId`, `empresaId` to `empresaBId`, `cobroEmpresaId` to `cobroBId`, and the current B person version to `personaBRowVersion` (8-byte Base64, no quotes). Use 03.05c response or a current authorized read. Record 04.18 balance and RowVersion. `orgBToken` is not required by the four requests; do not copy expired tokens. Confirm A and B are distinct and active.
4. As Global (01.04 if needed), set `organizacionId` to A and use 15.03 to identify an existing active authorized AdministradorEmpresa. `adminEmpresaEmail`: account email; `adminEmpresaNewPassword`: current password if mandatory change was completed; `adminEmpresaCodigoMfa`: current TOTP. 05.09 authenticates and 05.10 establishes A and updates `adminEmpresaToken`. Verify organization, role and effective customer/charge/payment permissions. If 403 indicates mandatory password change, never bypass it: only with account holder/appropriate administrator authorization, complete 05.02 (current password in `adminEmpresaPassword`, if MFA is already enabled, locally replace `"codigoMfa": null` in 05.02 with `"codigoMfa": "{{adminEmpresaCodigoMfa}}"`), 05.03 (new password in `adminEmpresaNewPassword`), 05.06 and, only if MFA is not enabled, 05.07–05.08; then 05.09–05.10. Do not reset existing MFA or change security policy. Stop if no eligible account exists.
5. Run 18.04–18.07 using A's `adminEmpresaToken`. 18.04 uses the real `{{personaBRowVersion}}`. All four must return 404 and 1/1 tests. Do not accept 401/403/400 as isolation evidence. 18.07 uses a pending test charge in B. Do not use real records or run 18.01–03 or other unauthorized cases.
6. Return as Global to B (01.04 and 02.03 with `organizacionId=organizacionBId`, copying its actual value). Read 03.05c and 04.18; compare original values and versions. Accepted scenario: unchanged test person name and telephone, pending company charge COP 950000 with unchanged version; individual charge paid with zero balance and two movements (200000 and 300000). These are fictional scenario values, not defaults to seed into a new environment. Restore original admission settings. Never share passwords, JWTs, refresh tokens or MFA secrets.
