> **Current E6 cutoff (2026-11-29):** [E1-R9 / E6 record](VALIDACION-E1-R9.md). 551/551 non-SQL tests; NuGet/npm audits reported no vulnerabilities; clean E5 source Gitleaks and C# formatting passed. Git history, hosted CI, CodeQL and production pending. The November 25 record is historical.

> **Historical cutoff (2026-11-25):** [Technical acceptance and production checklist](ACCEPTANCE-2026-11-25.md). 225/225 automated tests passed, none failed or skipped; prior NuGet/npm audits found no vulnerabilities (before the refresh fix). This cutoff supersedes conflicting historical counts and open items.

# Security hardening — Tramavirel

[Español / operational guide](SECURITY-HARDENING.es.md). Portfolio integration candidate; not production-certified. CI evidence must come from actual runs.

## Controls and scope

- ASP.NET Core Identity, five failed attempts / 15-minute lockout, MFA at login, 15-minute JWT, 30-minute idle and eight-hour absolute lifetime. Rotating refresh tokens are hashed in SQL and delivered in HttpOnly/SameSite Strict cookies for browsers; Secure in HTTPS production. Access tokens remain accessible to JavaScript; CSP is defense in depth, not a substitute for XSS prevention. JSON refresh is Development-only for non-browser clients.
- Auth validates session, user, active membership, organization context and permissions. Clientes and Cobros validate via Auth and require the tenant context even for global administrators. Do not trust caller-provided organization IDs. Role-specific DTOs restrict disclosure. EF filters are not SQL Server RLS; run tenant boundary tests.
- All three APIs have configurable per-connection-IP, per-process fixed-window rate limiting before authentication. Defaults: 600 requests per 60 seconds for Auth, 300 for Clientes/Cobros. No queue. Existing Auth policies: login 10, refresh 60, context 30 per default 60-second window. Variables per service: `RateLimit__GeneralEnabled`, `RateLimit__GeneralPermitLimit`, `RateLimit__GeneralWindowSeconds`, `RateLimit__AuthPermitLimit`, `RateLimit__AuthWindowSeconds`, `RateLimit__RefreshPermitLimit`, `RateLimit__ContextPermitLimit`. 429 ProblemDetails and Retry-After when available. Remote Auth temporary failure (including 429) is a fail-closed 503 challenge, not proof of revocation. Explicit 401/403 remains rejection. Configure trusted proxies before deployment; do not trust arbitrary forwarded addresses. Tune against real load/NAT; distributed limits remain future work.
- Dedicated Identity password recovery/initial activation provider: 30 minutes. Email confirmation provider: 24 hours. Previously issued password-reset tokens from the old provider must be reissued. TOTP and session lifetimes are unchanged.

## MFA data upgrade and keys

Only the Identity `AuthenticatorKey` and `RecoveryCodes` in `UsuarioToken.VALUE` are encrypted using authenticated Data Protection with account-specific and token-purpose-specific separation. TOTP requires a recoverable seed; hashing it is not suitable. Existing authenticators remain unchanged. No additional EF schema migration. Explicit offline transactional data protection, with no secret values logged.

Stop APIs; back up the target database and keys. Confirm the effective Auth connection (`AUTH_DB_CONNECTION_STRING` takes precedence), a local SQL test database with an `OrqelithAuth` prefix, and the account/key directory used to run Auth. Development default: `%LOCALAPPDATA%\Orqelith\MfaKeys`; override `Security__MfaKeyDirectory` with an absolute private directory outside source. Windows uses current-user DPAPI; Linux requires 0700 and an encrypted volume/external key protection before deployment. Production requires explicit path. Never publish the key ring.

From the extracted package, after build and any pending prior EF migrations:

```powershell
$root = 'C:\dev\Orqelith'
powershell.exe -NoProfile -File .\PROTEGER_MFA.ps1 -Root $root -Database OrqelithAuthValidacion
# After verified backup and target/key-ring confirmation:
powershell.exe -NoProfile -File .\PROTEGER_MFA.ps1 -Root $root -Database OrqelithAuthValidacion -Apply
powershell.exe -NoProfile -File .\PROTEGER_MFA.ps1 -Root $root -Database OrqelithAuthValidacion
```

Use the actual configured database name, not an arbitrary example. Verification reports counts only (exit 2 means pending rows); apply encrypts and verifies before commit, and is idempotent. An optional count-only SQL report is provided. Do not start the new runtime with pending plaintext rows. Test existing TOTP login, recovery codes, new MFA setup and process restart. Decryption failures must fail closed, not reset MFA or count as wrong TOTP. Rollback after encryption requires coordinated code, compatible database backup and key-ring restoration, not merely restoring source files. Preserve historical keys and the correct runtime account; do not overwrite subsequent real data without an approved recovery plan.

### Upgrade an existing local installation (without the package installer)

The new runtime rejects unprotected legacy secrets with “Protección MFA pendiente de actualización” (HTTP 502 was observed). Do not disable MFA or regenerate codes as a workaround. Stop Auth and any identity-writing process; back up the database **after** pending EF migrations (`BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM` and `RESTORE VERIFYONLY ... WITH CHECKSUM`) and back up the effective key ring to a private directory outside Git. Confirm that `AUTH_DB_CONNECTION_STRING`, `ConnectionStrings`, User Secrets and the launch profile point exclusively to the intended target. The tool only allows Development, local SQL and an `OrqelithAuth`-prefixed database exactly matching `ORQ_MFA_MIGRATION_DATABASE`. Do not enable this mode on a public server.

From the target local installation's `OrqelithAuth` directory (original database example; use the validation database name when appropriate):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ORQ_MFA_MIGRATION_DATABASE = 'OrqelithAuthDb'
dotnet run --launch-profile http -- --verify-mfa-secrets
# Only after verifying the target and backups:
dotnet run --launch-profile http -- --protect-mfa-secrets
if ($LASTEXITCODE -ne 0) { throw 'MFA protection incomplete' }
dotnet run --launch-profile http -- --verify-mfa-secrets
if ($LASTEXITCODE -ne 0) { throw 'MFA verification incomplete' }
Remove-Item Env:ORQ_MFA_MIGRATION_DATABASE -ErrorAction SilentlyContinue
```

The first verification may return exit code 2 for pending rows. The second must report `pendientes=0` and the expected number of verified records (not necessarily users). Back up the resulting key ring again; retain all historical keys and SQL backups in private, access-controlled storage. Start Auth under the same identity and key configuration and test the existing authenticator. Never publish secrets, key files, recovery codes or backups to GitHub. Remote production requires a separate offline migration procedure tested in staging; this local tool does not authorize it.

November 25, 2026 evidence: the original installation went from 2 pending records to 2 protected and subsequently 2 verified, 0 pending. SQL and key-ring backups were created, including a post-encryption key-ring backup, and existing MFA login was confirmed. No password changes, TOTP regeneration or repeated EF migration were required. A full restore drill and recovery-code workflows remain separate checks.

## Angular CSP

Production build uses a restrictive `index.production.html` policy: self-hosted scripts (no unsafe-inline/eval), same-origin connections, no objects/external fonts. Inline styles are permitted for Angular Material. Critical CSS inlining is disabled to avoid builder-injected inline handlers. Normal development remains unchanged. `npm.cmd start -- --configuration csp-review` adds a Report-Only HTTP policy, allowing local HMR sockets. Run `npm.cmd run build -- --configuration production`; test Console/Network, authentication, forms, dialogs, theme, navigation, refresh. Test actual enforcement by serving production output over HTTPS with same-origin reverse proxy; use `frontend/docs/csp-headers.conf` as an example. `frame-ancestors` requires an HTTP header, not meta. Report-Only warnings are not proof of enforcement. Do not weaken script policy to hide violations.

## Gitleaks, CodeQL and evidence

`security.yml` scans fetched Git history and checkout using Gitleaks with redaction. CodeQL analyzes C#, and JavaScript/TypeScript if the frontend is published. For private repositories enable `ENABLE_CODEQL=true` only with the required code scanning entitlement. Local scan with installed Gitleaks: `powershell.exe -NoProfile -File .\scripts\Scan-Secrets.ps1 -Root 'C:\Users\dex\Desktop\Orqelith_GitHub'`. Rotate exposed secrets and review historical exposure; removing a current file alone is insufficient. No remote history scan has been run here. Verify all relevant refs before publication.

`ci.yml` builds Release, runs non-SQL tests, audits transitive NuGet dependencies and uploads TRX/JSON. Optional manual `sql_tests=true` runs integration tests on an isolated disposable SQL Server Developer instance. Inspect the exact commit, actual workflow status, test counts, skipped tests and downloadable reports. Skipped jobs are not passes. Require successful Gitleaks/CodeQL runs and appropriate branch protection after the first real run. Current publicable overlay is backend-only; frontend CI evidence requires publishing its source and configuring build/tests there. Run local Angular validation and real browser CSP checks. Developer-run local tests total 225/225; final-commit hosted CI remains pending.

## Acceptance

Run cross-tenant reads, edits and payment operations with foreign IDs, missing context, operator permissions, suspension, context switch and revocation; verify no foreign side effects. Test 429 under a reduced limit in an isolated copy, then restore defaults; transient dependency 503 must not log out the user. Test valid/expired recovery and independent email tokens, existing MFA and restart. Run `VALIDAR.ps1 -SqlTests -DependencyAudit` with an isolated SQL connection and review TRX results. Do not publish until verified. WAF, SQL RLS, SIEM, Redis, Key Vault and production hosting remain out of scope.

References: [ASP.NET Core rate limiting](https://learn.microsoft.com/aspnet/core/performance/rate-limit), [Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/introduction), [Angular security](https://angular.dev/best-practices/security), [Gitleaks](https://github.com/gitleaks/gitleaks), [CodeQL](https://docs.github.com/code-security/code-scanning).

Idempotent refresh delivery recovery: [protocol and residual risks](HARDENING.md) and [evidence](ACCEPTANCE-2026-11-25.md).
