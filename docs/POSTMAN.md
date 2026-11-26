> **Current security update:** [Security and acceptance guide](SECURITY-HARDENING.md). Includes general rate limiting, CSP, 30-minute recovery, 24-hour email confirmation, MFA data protection, Gitleaks, CodeQL and CI evidence. Conflicting historical instructions are superseded.

# Full Postman guide — 115 requests

> **Current update:** [Organization administration](ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.

[Español](POSTMAN.es.md) · [Index](INDEX.md)

Files: `postman/Orqelith.postman_collection.json` and `postman/Orqelith.postman_environment.example.json` (a **secret-free** environment). No need to construct requests manually. **Never commit an exported environment after testing**; Postman stores session JWT/refresh values during the demo.

**Filtered lists:** existing list requests now use JSON-body POST instead of GET; no duplicate list operations were added. The collection grew from 76 to 99 requests due to the pagination/readiness folder. Re-import the collection **without overwriting your private environment**. See [Pagination and SignalR](PAGINATION_AND_REALTIME.md) for filtering/sorting examples.

## 1. Import and connect

1. Start the APIs (`:5101`, `:5102`, `:5103`) and verify `/health`.
2. Click **Import** in Postman and select both JSON files.
3. Select the imported environment (you may rename it locally).
4. Set `adminEmail` and `adminPassword` for your **own locally bootstrapped Global** user. Update `adminCodigoMfa` with a fresh six-digit code as needed; this is *not* the TOTP secret.
5. Adjust collection variables `authUrl`, `clientesUrl`, `cobrosUrl` only if you changed the default ports.

## 2. Suggested sequence

| Folder | Requests | Expectations / instructions |
|---|---:|---|
| **00 — Health** | 3 | Three `200` responses. |
| **01 — Global admin** | 5 | Login, user, roles and sessions; saves `globalAccessToken`. |
| **02 — MFA** | 2 | **One-time for a new Global**. Setup returns a secret; register in an authenticator app, then enable with current TOTP. Skip if already enabled. |
| **03 — Tenant context** | 5 | Create tenant A, list, select context, audit. `accessToken` needs tenant context. |
| **04 — Customers** | 8 | Create/update natural and corporate customers in current tenant. |
| **05 — Charges/payments** | 18 | COP 500,000 → installment 200,000 → 300,000 due → payment 300,000 → balance zero; expected `409` conflicts and idempotency checks. |
| **06 — Onboarding** | 12 | Add Company Admin and Operator; **confirm email before membership assignment**; Company Admin needs their own MFA. |
| **07 — Negative security** | 8 | `401` no token, `403` denied permissions, `200` permitted reads. |
| **08 — Tenant A/B isolation** | 6 | Global creates tenant B/person B; Operator A and Admin A receive `404`; Global in B receives `200`. |
| **09 — Sessions/account** | 9 | Refresh, email, reset, revoke and logout. **Manual and disruptive**, not for bulk Runner. |
| **10 — Paging and readiness** | 8 | Filtered JSON POST listings, page boundaries and `/health/ready`. |

Do **not** run the whole collection blindly: MFA enrollment and session revocation mutate state. Negative HTTP results `401`, `403`, `404` and `409` are often *expected*; inspect Postman's **Test Results**.

## 3. Key variables

| Variable | Populated by |
|---|---|
| `globalAccessToken` | Global login (01-01) |
| `organizacionId` | Create tenant (03-01) |
| `accessToken` | Switch tenant context (03-03) |
| `personaId`, `empresaId` | Create customers (04) |
| `cobroId` and idempotency keys | Financial flow (05) |
| `adminEmpresaToken`, `operadorToken` | Login/context (06) |
| `organizacionBId`, `orgBToken`, `personaBId` | Tenant isolation (08) |
| `emailConfirmUserId`, `emailConfirmToken` | Confirmation email through Mailpit/SMTP (09-04) |
| `recoveryUserId`, `recoveryToken`, `recoveryNewPassword` | Reset email and test-only new password (09-06) |
| `sesionId` | POST sessions 09-01; select a real session belonging to the user (09-07) |

## 4. MFA and HTTP codes

- Each account has its **own** TOTP secret; do not use the Global authenticator entry for Company Admin.
- A `401` on an Operator permissions check might be an expired session: rerun 06-10 and 06-11, then retry. A properly authenticated denied action should return the **expected 403**.
- The author's current local recent-admin-MFA authorization window is **60 minutes**, while an access JWT can expire after 30 minutes. Verify this change is included when exporting live local source.
- A `403` while attempting to read tenant B's person from tenant A can be caused by the recent-MFA rule, not actual record isolation. Test 08-05 expects **404** using a freshly authenticated tenant-A administrator.

## 5. Email-token cases still pending

- **09-04** requires a real Identity email-confirmation `UsuarioId` (GUID) and a **delivered confirmation token** (not stored as plaintext in SQL Server).
- **09-06** requires a real reset `UsuarioId` and token plus a new **test account** password; may revoke sessions.
- Local Mailpit **has not yet been installed**. The integration exists, but these two Postman requests **must not be marked as passed**. See [Mail](MAIL.md).

## 6. Fresh-clone note

Reviewers should provision a Global and tenant before testing; later folders depend on values created earlier. No reusable JWT, account password or actual TOTP secret is committed. A quick functional demo can stop after folders 00–05.


## Secure session transport and acceptance
See [hardening and acceptance](HARDENING.md). JSON refresh is Development-only for non-browser clients; Angular uses an HttpOnly cookie.
