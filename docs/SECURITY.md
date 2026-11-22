# Security controls and outstanding risks

[Español](SECURITY.es.md)

Implemented: ASP.NET Core Identity password hashing/lockout, signed JWTs and rotating refresh, TOTP MFA, per-session `sid` revocation, Global/Company Admin/Operator roles, tenant memberships, permissions and `org_id` scope. Business APIs validate token/session with Auth and fail closed on remote validation failure. Tenant-scoped repositories and SignalR enforce organization boundaries. Auth has rate limiting on public authentication routes.

**Not yet production-certified:** review Auth CORS policy for Angular deployment, request limits beyond login endpoints, trusted proxy handling, TLS and response headers, safe secret management, redaction of JWT/MFA/connection values in logs, direct/transitive NuGet security advisories, negative POST listing regression (401/403/404, A/B isolation), clean clone verification and concurrent revocation/load tests.

**GitHub hygiene:** never commit `.env`, `appsettings.Development.json`, real Postman environments, JWT keys/tokens, credentials, database files, logs, binary output, certificates or backups. Only placeholder examples belong in the repository. A clean GitHub repository is **not equivalent** to permission to deploy with customer data.
