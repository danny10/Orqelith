# Postman — usage and testing guide

[Español](POSTMAN.es.md)

## Import

- `postman/Orqelith.postman_collection.json`: **84 actual REST requests**, folders **00–10**, including variable-saving test scripts.
- `postman/Orqelith.postman_environment.example.json`: **secret-free** starter environment. Duplicate privately in Postman, fill credentials/tokens locally, and select that environment.
- `postman/Orqelith_Regresion_POST_Seguridad.postman_collection.json`: **17 separate POST security regression scenarios**, not extra endpoints.

**Do not upload** your filled Postman environment or access/refresh tokens. In the HTML tester use JWT **values**, never variable strings such as `{{operadorToken}}`.

## Folder workflow

| Folder | What to run / prerequisites |
| --- | --- |
| `00` | API health endpoints |
| `01` | Global admin login, self, roles, session validation/listing |
| `02` | First-time TOTP MFA enrollment only |
| `03` | Create tenant A, list/switch context, memberships and audit |
| `04` | Create/list/get/update individual and business customers |
| `05` | COP 500,000 charge → COP 200,000 installment → COP 300,000 balance → final payment → zero balance; idempotent retries, 409 rejection, company charge for SignalR |
| `06` | Company Admin/Operator registration, membership and tenant-context tokens |
| `07` | Negative authorization cases (401/403) |
| `08` | Tenant B creation and data isolation demonstration |
| `09` | Sessions, refresh, revocation, logout, email flows; `09-04` and `09-06` need actual email tokens and remain unverified |
| `10` | POST+JSON paginated listings and readiness |

**Create the first Global admin** with the local bootstrap script. Folders 06, 08 and 09 depend on previous setup and some requests change or revoke data; inspect them before running the entire collection.

## Important variables

`authUrl` / `clientesUrl` / `cobrosUrl`: `http://localhost:5101` / `5102` / `5103`.
`adminEmail` / `adminPassword`: your locally bootstrapped Global credentials.
`globalAccessToken`: Global JWT. `adminCodigoMfa`: current Global TOTP.
`organizacionId` / `organizacionBId`: created tenant IDs.
`adminEmpresaToken`: **tenant A** company admin JWT from `06 → 09`.
`operadorToken`: **tenant A** operator JWT from `06 → 11`.
`orgBToken`: tenant B context token from `08 → 02`.
`personaId` / `empresaId` / `cobroId` / `cobroEmpresaId`: previously created resource IDs.
`sesionId`: operator session ID shown by `GetMySessionId()` in the HTML tool.

## POST listing example

```http
POST http://localhost:5102/api/personas/listar
Authorization: Bearer <TENANT_CONTEXT_JWT>
Content-Type: application/json
```

```json
{"pagina":1,"tamanoPagina":20}
```

Charges list: `POST /api/cobros/listar` with e.g. `{"pagina":1,"tamanoPagina":20,"personaId":"<CUSTOMER_GUID>"}`. The DTO for each module defines permitted filters and sort fields. Single-item fetch endpoints remain `GET /resource/{id}`.

## SignalR session revocation demonstration

Connect **three distinct tenant-context JWTs** to the local HTML tool (Charges port 5103): Company Admin A, Operator A, B. Use main collection `05 → 16` to create a company charge. A users receive `cobro.changed`; B receives nothing. In Operator panel click **Consultar sesión**, copy the returned `sid`, run `09 → 07` using `{{operadorToken}}` to revoke it (204), and verify automatic socket closure. Then run `05 → 17` with `{{adminEmpresaToken}}`: A receives `updated`, revoked Operator does not, B does not. See [SignalR details](SIGNALR.md).

## Negative security tests

The separate 17-case collection expects 401 without/malformed JWT, 403 on missing permission, 200 tenant-filtered listings, 404 for out-of-tenant IDs and 400 for invalid page size/sorting. Expected statuses are **test objectives, not newly certified results**.

## MFA/email

TOTP comes from the user-linked authenticator app, not a Postman-generated code. `09-04` (email confirmation) and `09-06` (password reset confirmation) require email-delivered tokens and are not marked end-to-end verified.
