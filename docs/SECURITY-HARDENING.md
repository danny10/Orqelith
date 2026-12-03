# Security hardening — Tramavirel

[Español](SECURITY-HARDENING.es.md). Controls require environment-specific configuration; this is not production certification.

## Controls and scope

- ASP.NET Core Identity, five failed attempts / 15-minute lockout, MFA at login when enabled (mandatory for Global Administrator before administration), 15-minute JWT, 30-minute idle and eight-hour absolute lifetime. Rotating refresh tokens are hashed in SQL and delivered in HttpOnly/SameSite Strict cookies for browsers; Secure in HTTPS production. Access tokens remain accessible to JavaScript; CSP is defense in depth, not a substitute for XSS prevention. JSON refresh is Development-only for non-browser clients.
- Auth validates session, user, active membership, organization context and permissions. Clientes and Cobros validate via Auth and require the tenant context even for global administrators. Do not trust caller-provided organization IDs. Role-specific DTOs restrict disclosure. EF filters are not SQL Server RLS; run tenant boundary tests.
- All three APIs have configurable per-connection-IP, per-process fixed-window rate limiting before authentication. Defaults: 600 requests per 60 seconds for Auth, 300 for Clientes/Cobros. No queue. Existing Auth policies: login 10, refresh 60, context 30 per default 60-second window. Variables per service: `RateLimit__GeneralEnabled`, `RateLimit__GeneralPermitLimit`, `RateLimit__GeneralWindowSeconds`, `RateLimit__AuthPermitLimit`, `RateLimit__AuthWindowSeconds`, `RateLimit__RefreshPermitLimit`, `RateLimit__ContextPermitLimit`. 429 ProblemDetails and Retry-After when available. Remote Auth temporary failure (including 429) is a fail-closed 503 challenge, not proof of revocation. Explicit 401/403 remains rejection. Configure trusted proxies before deployment; do not trust arbitrary forwarded addresses. Tune against real load/NAT; distributed limits remain future work.
- Dedicated Identity password recovery/initial activation provider: 30 minutes. Email confirmation provider: 24 hours. Previously issued password-reset tokens from the old provider must be reissued. TOTP and session lifetimes are unchanged.


Public registration is disabled. Branch assignment grants no business permissions; pausing new module admissions does not revoke existing authorized operations. Personal accounts and space are independent of memberships; approval decisions do not execute payments. Payments require idempotency and transactional persistence. See [tenant authorization](SECURITY-MULTITENANCY.md) and [API](API.md).

## MFA data upgrade and keys

Only the Identity `AuthenticatorKey` and `RecoveryCodes` in `UsuarioToken.VALUE` are encrypted using authenticated Data Protection with account-specific and token-purpose-specific separation. TOTP requires a recoverable seed; hashing it is not suitable. Existing authenticators remain unchanged. No additional EF schema migration. Explicit offline transactional data protection, with no secret values logged.

Stop APIs; back up the target database and keys. Confirm the effective Auth connection (`TRAMAVIREL_AUTH_DB_CONNECTION_STRING` takes precedence), a local SQL test database with an `OrqelithAuth` prefix, and the account/key directory used to run Auth. Legacy Development default: `%LOCALAPPDATA%\Orqelith\MfaKeys`; fresh installations configure their private directory per [setup](SETUP.md); override `Security__MfaKeyDirectory` with an absolute private directory outside source. Windows uses current-user DPAPI; Linux requires a private 0700 directory; outside Development set `Security__DataProtectionCertificatePath` (absolute PKCS#12 with private key) and `Security__DataProtectionCertificatePassword` through private configuration. The certificate protects newly generated keys in both Auth rings. Windows retains DPAPI when no certificate is configured. Existing keys are not re-encrypted and the Identity discriminator is unchanged. Retain old keys and certificates for recovery; verify encrypted storage and isolated restore before production. Never publish the key ring.

Use the actual configured database name, not an arbitrary example. Verification reports counts only (exit 2 means pending rows); apply encrypts and verifies before commit, and is idempotent. Do not start the new runtime with pending plaintext rows. Test existing TOTP login, recovery codes, new MFA setup and process restart. Decryption failures must fail closed, not reset MFA or count as wrong TOTP. Rollback after encryption requires coordinated code, compatible database backup and key-ring restoration, not merely restoring source files. Preserve historical keys and the correct runtime account; do not overwrite subsequent real data without an approved recovery plan.

### Upgrade an existing local installation (without the package installer)

The new runtime rejects unprotected legacy secrets with “Protección MFA pendiente de actualización” (HTTP 502). Do not disable MFA or regenerate codes as a workaround. Stop Auth and any identity-writing process; back up the database **after** pending EF migrations (`BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM` and `RESTORE VERIFYONLY ... WITH CHECKSUM`) and back up the effective key ring to a private directory outside Git. Confirm that `TRAMAVIREL_AUTH_DB_CONNECTION_STRING`, `ConnectionStrings`, User Secrets and the launch profile point exclusively to the intended target. The tool only allows Development, local SQL and an `OrqelithAuth`-prefixed database exactly matching `ORQ_MFA_MIGRATION_DATABASE`. Do not enable this mode on a public server.

From the target local installation's `OrqelithAuth` directory (use only the authorized database and effective connection):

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

A full restore drill and recovery-code workflows require separate verification.

## Second factor and MFA recovery

`POST /api/auth/mfa/recovery-codes` requires an authenticated session, password and current TOTP (`password`, `codigo`); browser transport also validates the refresh credential. It returns ten 128-bit codes represented by 32 hexadecimal characters in `codigos`. Only hashes are stored; generating a set replaces the previous one. Never log or commit codes. Each recovery code can be used only once in `codigoMfa` at login; it does not replace the password. Generation, consumption and lockout use a transaction and account lock. Consumed TOTPs are tracked using HMAC with 180-second retention; reuse is rejected. Global MFA must remain enabled. Configure and verify recovery only with isolated test accounts.

The `MFA_RECOVERY_CODE_USED` event is saved with consumption in the existing transaction; it includes actor, UTC time and correlation, not credentials. Audit failure rolls back consumption and no session is issued. The audit records consumption even if later access is denied; it is not a successful-login event. It is displayed in administrative audit and does not require email. The targeted regression passed consumption, normal TOTP, invalid input, replay, concurrency and SQL rollback checks; see [testing](TESTING.md).

## Angular CSP

Production build uses a restrictive `index.production.html` policy: self-hosted scripts (no unsafe-inline/eval), same-origin connections, no objects/external fonts. Inline styles are permitted for Angular Material. Critical CSS inlining is disabled to avoid builder-injected inline handlers. Normal development remains unchanged. `npm.cmd start -- --configuration csp-review` adds a Report-Only HTTP policy, allowing local HMR sockets. Run `npm.cmd run build -- --configuration production`; test Console/Network, authentication, forms, dialogs, theme, navigation, refresh. Test actual enforcement by serving production output over HTTPS with same-origin reverse proxy; use `frontend/docs/csp-headers.conf` as an example. `frame-ancestors` requires an HTTP header, not meta. Report-Only warnings are not proof of enforcement. Do not weaken script policy to hide violations.

## Gitleaks, CodeQL and evidence

`security.yml` scans fetched Git history and checkout using Gitleaks with redaction. CodeQL analyzes C#, and JavaScript/TypeScript when analysis is enabled. For private repositories enable `ENABLE_CODEQL=true` only with the required code scanning entitlement. From the repository root with Gitleaks installed: `powershell.exe -NoProfile -File .\scripts\Scan-Secrets.ps1 -Root (Get-Location).Path`. Rotate exposed secrets and review historical exposure; removing a current file alone is insufficient. Scan scope corresponds to the references fetched in each run. Verify all relevant refs before publication.

`ci.yml` builds Release, runs non-SQL tests, audits transitive NuGet dependencies and uploads TRX/JSON. Automatic SQL integration on push and pull request (manual `sql_tests=true`) runs on an isolated disposable SQL Server Developer instance. Inspect the exact commit, actual workflow status, test counts, skipped tests and downloadable reports. Skipped jobs are not passes. Require successful Gitleaks/CodeQL runs and appropriate branch protection after the first real run. The repository includes backend and Angular. CI build, tests and scan results are recorded by commit in [Testing](TESTING.md). Run local Angular validation and real browser CSP checks.

## Acceptance

Run cross-tenant reads, edits and payment operations with foreign IDs, missing context, operator permissions, suspension, context switch and revocation; verify no foreign side effects. Test 429 under a reduced limit in an isolated copy, then restore defaults; transient dependency 503 must not log out the user. Test valid/expired recovery and independent email tokens, existing MFA and restart. Follow [testing](TESTING.md) for isolated SQL tests and dependency audits; review TRX results. Do not publish until verified. WAF, SQL RLS, SIEM, Redis, Key Vault and production hosting remain out of scope.

References: [ASP.NET Core rate limiting](https://learn.microsoft.com/aspnet/core/performance/rate-limit), [Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/introduction), [Angular security](https://angular.dev/best-practices/security), [Gitleaks](https://github.com/gitleaks/gitleaks), [CodeQL](https://docs.github.com/code-security/code-scanning).

## Session transport, delivery recovery and operations

Angular uses the same-origin proxy, a non-secret random `X-Orqelith-Session` handle and credentials-enabled requests. Auth sends refresh credentials only in HttpOnly, SameSite=Strict cookies (Secure in production); the legacy JSON field is empty. The short-lived 15-minute access JWT remains in memory; sessionStorage/localStorage retain non-secret session identifiers and browser handles for restoration, not credentials. Legacy storage is removed; sign in again. This does not fully prevent XSS. Idle (30 min), absolute (8 h), rotation and revocation rules remain. MFA is mandatory for the Global Administrator and checked at sign-in when enabled; changing organization does not require another code during a valid session.

Production requires HTTPS and a same-origin gateway; trust forwarded headers only from known proxies. Set `BrowserSession__AllowedOrigins__0=https://<actual-origin>`; development-only body transport is disabled in production. Strip Cookie/Set-Cookie on non-Auth routes, because __Host- cookies require Path=/; never log credentials. Custom header, origin checks and Fetch Metadata protect cookie operations against cross-origin requests. No wildcard CORS. Tabs sharing a browser handle coordinate through Web Locks. A page unload can interrupt HTTP delivery after SQL rotation commits. Delivery recovery stores a random operation identifier in browser storage, never a JWT, refresh credential or secret proof. Login establishes a second HttpOnly/SameSite Strict/Secure-over-HTTPS cookie. For the exact same operation within 15 seconds, Auth derives the successor using a domain-separated HMAC and requires the exact stored hash to identify a still-active successor in the same session, user, context and MFA/lifetime state. It never reactivates the revoked token or creates a second rotation for that delivery. A different proof/id, revoked or expired successor, or Development JSON reuse is rejected; membership and lockout are checked again. This does not extend the 15-minute/30-minute/eight-hour limits or count as activity. One new login is required after installation. An attacker capturing both cookies and the exact identifier could repeat the same delivery within the bounded window: this is not cryptographic device binding. TLS, CSP, origin restrictions and redaction of sensitive headers remain mandatory. Auth uses `Jwt:RefreshDeliveryKey` when configured and derives a domain-separated subkey; HS256 mode without a dedicated secret uses `Jwt:Key`. RS256 transition requires the dedicated Auth-only delivery secret. Outside the window or on revocation/expiration, fail closed. No guarantee is made for every interruption, including interrupted context changes. Native Postman body transport is Development-only; cookie tests are included.

Initial configurable per-IP per-instance limits: `RateLimit__AuthPermitLimit=10`, `RateLimit__RefreshPermitLimit=60`, `RateLimit__ContextPermitLimit=30`, `RateLimit__AuthWindowSeconds=60`. Tune for NAT, workload and trusted proxy topology; add distributed gateway limits. SQL application lock serializes per-account login attempts; five failures still trigger the Identity lockout.

Structured `ACCOUNT_LOCKED` and `REFRESH_REUSE_REJECTED` events support external alerting. Suggested rules: repeated lockouts across accounts in ten minutes, refresh reuse spikes, bursts of 401/403/429 or audit failures. No external SIEM or alert receiver has been provisioned. Never log credential material. Proposed retention: 365 days online administrative audit, protected archive according to legal/contract/privacy obligations; review monthly, restrict access, encrypt backups and verify restores. `scripts/audit-retention-report.sql` counts audit, expired refresh, recovery, idempotency and Outbox records in the selected database. The 365-day review threshold is not permission to delete. Retain payment history, idempotency keys and reconciliation events; deletion could permit duplicates or break reconciliation. The recovery queue retains its 30-minute expiry. Automatic record deletion is deferred by an approved local-scope decision. No new purge without approved policy, archive, backup and tests. Approve retention and alert rules before deployment.

Backend dependency audit and Dependabot configuration are included; optional local npm/NuGet audits are available. Use environment/user-secrets/secret manager; rotate exposed secrets. UI shares SVG icons, status, pagination, skeleton, notifications and confirmation dialogs; responsive Emerald styling, debounced search, persisted page size and typed organization form. Backend organization response contracts are typed; restricted public DTO, centralized access checks, RowVersion and transactional audit remain. No additional migration for cookie transport; prior organization migration included.

Verification: follow the [testing guide](TESTING.md) in an isolated copy with .NET 10 and Node as described in [setup](SETUP.md); run SQL tests on a local isolated test instance, never unrelated or business databases. Verify EF snapshot, lint/build/xUnit/Vitest, Postman, two-tenant role and context access, suspension, concurrent login/refresh, logout and reload. Test real HTTPS cookies without exposing values. Static validation is not a substitute for these checks; do not publish before passing them.

### Activity and expiration

`POST /api/auth/session/activity` records user interaction. Automatic list refresh, `session/validate` and `refresh` do not extend inactivity. A client can simulate activity, so the eight-hour absolute limit remains mandatory. Migration `20261123010000_DuracionSesiones` added `INICIO_SESION_UTC` and `ULTIMA_ACTIVIDAD_UTC`; legacy sessions without valid timestamps require a new login.

## Recovery and local-environment limits

Recovery persists requests in Auth-owned `PasswordRecoveryRequest` through additive migration `20261201100000_DurablePasswordRecovery`. HTTP 202 is returned after committing an encrypted request, before account lookup or SMTP; an unavailable queue or its 64-entry capacity returns 503 without distinguishing existing accounts. The worker processes only active, confirmed accounts. Reset tokens are never stored in the queue. Addresses use the persistent Auth key directory (`Security:MfaKeyDirectory`) with a purpose distinct from MFA. Preserve the directory, ACLs, Windows account and encrypted backup; the Identity key ring is unchanged.

A conditional update claims a five-minute lease. SMTP failures retry up to five attempts with bounded exponential backoff; requests expire after 30 minutes and are purged even when sending is disabled. SMTP is not part of the SQL transaction: a crash after sending but before acknowledgement can produce a second message; exactly-once delivery is not guaranteed. Users can request recovery again after expiry or exhaustion. Identity reset tokens retain their 30-minute lifetime. Mail remains disabled by default. The isolated test verified local SMTP without STARTTLS and recovery; an external provider and STARTTLS are deferred.

## JWT transition and key rotation

Shared configuration supports legacy HS256 and RS256. Only Auth signs; Clientes and Cobros receive neither the private key nor the refresh secret. Configuration options: `Jwt:SigningAlgorithm`, `Jwt:RsaSigningKeyId`, `Jwt:RsaPrivateKey` (base64 PKCS#8 DER), `Jwt:RsaPublicKeys:<kid>` (base64 SPKI DER), `Jwt:AcceptLegacyUntilUtc`, `Jwt:RefreshDeliveryKey`. Coexistence explicitly binds the algorithm to the key type; no token-supplied key URL is fetched. The 15-minute JWT, existing one-minute clock skew, session limits, MFA, revocation and claims remain unchanged. Auth generates successors with a new independent refresh secret; only recovery of a successor already committed under the old key can use the legacy calculation during coexistence, within the original 15-second delivery window and with the same session checks. Revoked tokens are never reactivated.

**Local validation only, after package and isolated-test approval.** The `Existing` launcher mode and existing fresh-install workflow remain compatible with HS256 and do not rotate keys automatically. RSA scripts are scoped to `Orqelith_Validacion` and store DPAPI-encrypted private material outside the repository under `%LOCALAPPDATA%\Orqelith\JwtKeysValidacion`. They do not modify shared User Secrets, GitHub or databases. Run from the validation root with approved Node and .NET, after checking migrations and stopping only the validation APIs:

```powershell
.\scripts\PREPARAR_JWT_RS256_VALIDACION.ps1 -Kid rsa-v1
# Confirm locally; never share private files.
$deadline = [DateTime]::UtcNow.AddMinutes(40).ToString('yyyy-MM-ddTHH:mm:ssZ')
.\scripts\INICIAR_VALIDACION.ps1 -JwtMode Prepare -JwtKid rsa-v1 -JwtAcceptedKids rsa-v1 -JwtLegacyUntilUtc $deadline
```

Check readiness and existing HS256 tokens across the three APIs. Stop the validation APIs and retain the same `$deadline` (more than 16 minutes remaining):

```powershell
.\scripts\INICIAR_VALIDACION.ps1 -JwtMode Transition -JwtKid rsa-v1 -JwtAcceptedKids rsa-v1 -JwtLegacyUntilUtc $deadline
```

Check refresh and RS256 issuance without a new login for active sessions, HTTP/SignalR, revocation and isolation. Do not unnecessarily extend coexistence (the local scripts cap it at one hour). After the deadline and at least 16 minutes from the last HS256 issuance, restart only the validation APIs:

```powershell
.\scripts\INICIAR_VALIDACION.ps1 -JwtMode Final -JwtKid rsa-v1 -JwtAcceptedKids rsa-v1
```

Verify rejection of HS256, unapproved algorithms and unknown `kid`, plus normal refresh of still-valid sessions. Final mode overrides the effective symmetric key only in validation processes; removing stored shared secrets from other copies requires separate review. Use isolated secret profiles before production. Never include private material, tokens or configuration dumps in evidence.

Subsequent RSA rotation: generate a new `kid` with the preparation script (preserves the refresh secret), start Final with the previous signing key and both public keys accepted, check readiness, then restart with the new signing key and both accepted. At least 16 minutes after the last token issued with the old key, restart with only the new public key. Do not delete historical keys without authorization. Rollback: preserve private configuration and keys; before HS256 retirement, a temporary coexistence mode can be restored; afterward prefer rolling forward with a still-trusted prior RSA key. Never reactivate a compromised key. HS256/Dual/Final transition was verified on isolated Windows hosts and databases; RS256 was not activated in Validation and execution of every production rotation script is not established.

## Email and administrative activation

SMTP and Mailpit are not installation prerequisites. The `SmtpEmailDelivery` adapter exists, but `Mail:SecurityFlowsEnabled` defaults to false; local SMTP delivery and password recovery were verified in an isolated environment. An external provider and STARTTLS have not been verified and are deferred. Do not enable this flag in the working installation to repeat tests. First Global is created offline; enterprise/personal accounts use administrative activation (`enviarInvitacion=false`), initial password and mandatory password change. Confirmation delivery, invitation resend and reset reject calls while mail is disabled. Confirmation endpoint validates Identity tokens; invalid token returns 401. Never invent tokens or modify SQL. Future mail enablement requires a provider, private config, TLS, verified sender and end-to-end tests; out of scope. `--dev-confirm-email` is a Development-only offline utility, not a public API or prerequisite for the new flow.
