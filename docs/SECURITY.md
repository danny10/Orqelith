# Security controls and outstanding risks

[Español](SECURITY.es.md)

Implemented: ASP.NET Core Identity password hashing/lockout, signed JWTs and rotating refresh, TOTP MFA, per-session `sid` revocation, Global/Company Admin/Operator roles, tenant memberships, permissions and `org_id` scope. Business APIs validate token/session with Auth and fail closed on remote validation failure. Tenant-scoped repositories and SignalR enforce organization boundaries. Auth has rate limiting on public authentication routes.

**Not yet production-certified:** review Auth CORS policy for Angular deployment, request limits beyond login endpoints, trusted proxy handling, TLS and response headers, safe secret management, redaction of JWT/MFA/connection values in logs, direct/transitive NuGet security advisories, negative POST listing regression (401/403/404, A/B isolation), clean clone verification and concurrent revocation/load tests.

**GitHub hygiene:** never commit `.env`, `appsettings.Development.json`, real Postman environments, JWT keys/tokens, credentials, database files, logs, binary output, certificates or backups. Only placeholder examples belong in the repository. A clean GitHub repository is **not equivalent** to permission to deploy with customer data.

## Current rate limits and account lockout

**Separate implemented controls in `OrqelithAuth`:**

| Mechanism | Verified source configuration | Scope |
| --- | --- | --- |
| `auth-public` rate limit | Fixed window of **10 requests per minute per IP**, **0** queued requests; **HTTP 429** on rejection | Only endpoints annotated with `[EnableRateLimiting("auth-public")]`, including selected Auth, MFA and email-security actions. Not a global limit on all services. |
| ASP.NET Core Identity lockout | **5** failed attempts; **15-minute** account lockout; enabled for newly registered users | Account-based, not IP-based; wrong passwords and invalid MFA codes count in `AuthService.LoginAsync`. |

`login`, `register`, `refresh` and `contexto/{organizacionId}` carry `auth-public`; MFA/email security controllers also use that policy. `401` is an authentication failure, **not** the same as a `429` throttling response. These are current code settings, **not production-tested thresholds**.

**Before public production deployment (planned, not implemented):** recalibrate limits using load testing and `429` metrics to **avoid false positives** for legitimate users, especially multiple users behind NAT, corporate networks and shared/mobile IPs. Assess per-endpoint limits and correctly configured trusted reverse proxies; do not accept forwarded IP headers blindly. Publishing source code on GitHub is distinct from deploying an Internet-facing production service.

**Angular contract:** distinguish `429` from authentication failures, avoid aggressive automatic retries, show neutral account-lockout messaging, and do not invent an exact remaining lockout duration unless an API supplies it.

## Permissions and tenant-aware authorization

`OrqelithCommon/Security/Permissions.cs` defines the permission claims (`orq_permission`); controllers enforce permission policies. Scoped JWTs include `org_id` and session `sid`, and Auth revalidates session/claims. A default authorization fallback denies new endpoints unless explicitly marked anonymous.

| Permission | Source-verified purpose |
| --- | --- |
| `clientes.read` / `clientes.write` | Read/list or create/update people and companies. |
| `cobros.read` / `cobros.write` | Read/list or create/update charges. |
| `pagos.read` / `pagos.write` | View balances/movements or record payments/installments. |
| `usuarios.manage` | Authorized user/membership management. |
| `organizaciones.manage` | Global organization administration. |
| `auditoria.read` | Authorized access to audit endpoints. |

`AdministradorGlobal` has global permissions; `AdministradorEmpresa` the business set; `Operador` only its configured membership permissions intersected with `OperatorAllowlist` (**not automatically every allowed permission**). Privileged roles also require recent MFA for permission-protected operations. Frontend permission guards improve UX but never replace server authorization.

## Production boundaries

TLS, strict CORS origins, trusted proxies, secret storage, abuse monitoring, load tests and independent security review remain production hardening work, not completed features. Verified tenant isolation and SignalR session-revocation scenarios are not blanket security certification.
