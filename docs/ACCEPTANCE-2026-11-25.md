# Orqelith — Local release acceptance and security

[Español](ACCEPTANCE-2026-11-25.es.md) · [Index](INDEX.md)

**Cutoff:** November 25, 2026 (Colombia). **Status:** local acceptance passed within the evaluated scope; not production certification or a hosted CI run. This report supersedes conflicting historical counts and open items. The validation source remains authoritative for contracts and configuration.

## 1. Architecture and scope

Three .NET 10 / ASP.NET Core / EF Core 10 APIs, SQL Server 2022, and shared library `OrqelithCommon`. Auth (5101) owns identities, MFA, sessions, organizations, memberships and audit; Clientes (5102), individuals and business customers; Cobros (5103), charges, installments, payments, balances, movements and idempotency. Each API has its own database. Angular 22.3, Angular Material, Signals and TypeScript provide the administration UI (4200). The administration phase was accepted; full commercial screens, inventory, sales, invoicing and reporting remain roadmap items. Tenant organizations are distinct from corporate customers.

## 2. Final execution evidence

| Project | Total | Passed | Failed | Skipped |
|---|---:|---:|---:|---:|
| OrqelithAuth.Tests | 108 | 108 | 0 | 0 |
| OrqelithClientes.Tests | 30 | 30 | 0 | 0 |
| OrqelithCobros.Tests | 35 | 35 | 0 | 0 |
| **Backend** | **173** | **173** | **0** | **0** |
| Angular / Vitest | 52 | 52 | 0 | 0 |
| **Total** | **225** | **225** | **0** | **0** |

The developer ran `VALIDAR_CAMBIOS.ps1` from the November 25 delivery against the local validation copy. The script enables isolated SQL tests, checks the Auth model snapshot with `has-pending-model-changes`, builds the solution, runs all three xUnit projects, Angular lint/build and Vitest. The final message was `VALIDACION AUTOMATIZADA OK`; subsequent inspection of the three TRX files confirmed the counts. Vitest 4.1.12: 16/16 files and 52/52 tests. Node's experimental localStorage warning did not cause failures. Audits from the earlier 201-test run, before the refresh fix: `dotnet list Orqelith.sln package --vulnerable --include-transitive` found no vulnerable packages across the seven projects; `npm.cmd audit` found 0 vulnerabilities. This does not rule out unknown vulnerabilities.

Local evidence: `TestResults/correcciones_25nov_20261125_215200_142/` (three TRX files); retain privately. Do not publish screenshots or raw reports containing personal data or credentials without sanitization. No Git commit or full working-tree hash was verified, so these results are not attributed to a published branch. This report records developer-provided screenshots and results, not an independently repeated execution.

### Session recovery regression and delivery

The observed HTTP 499 after SQL rotation led to the idempotent delivery recovery described in [hardening](HARDENING.md) and the [reload guide](../frontend/docs/REFRESH_RELOAD.md). The new run added 19 Auth and 5 Vitest tests: 225/225. The developer reported 9/9 manual checks in validation (F5, Ctrl+R, context, tabs, MFA, revocation and logout) and 5/5 in the original. Network showed four interrupted requests and two 200 responses, with the session retained. This does not establish that `REFRESH_DELIVERY_RECOVERED` was specifically emitted. Process paths confirmed validation APIs; the effective database connection for that round was not provided. Original-patch SHA-256 verification is a separate step. No new EF migration or dependency for the refresh fix. Publication and final-commit scans remain pending.

The original MFA data upgrade was verified: 2 protected records followed by 2 verified, 0 pending; login with the existing authenticator confirmed. See [security](SECURITY-HARDENING.md).

## 3. API and SQL technical acceptance

Targeted collection `Orqelith - Aceptación técnica pendiente 25-11`: 113 designed requests. Acceptance tracking records collection closure; detailed results for 018–113 are available in the tracking history, but individual evidence for 001–017 was not available in this review. Do not confuse the 113 manual cases with the 225 automated tests or the repository's general collection.

| Cases | Scenario |
|---|---|
| 001–028 | Setup, positive controls and fixtures in two organizations |
| 029–058 | Company Administrator A: context, own reads, foreign access denied, management restrictions |
| 059–085 | Missing JWT, Operator and Consulta: permissions and ownership scope |
| 086–099 | Contextual Global: bidirectional isolation, B unchanged |
| 100–113 | Account/membership batches, no-op, preserved session and audit |

Results: 401 for missing authentication, 403 for denied policies, 404 for out-of-scope resources, and expected 200/201/204 positive controls. Consulta accessed the charges list (083), which alone does not establish retrieval of records when empty. The B financial fixture retained its balance of 500000 and zero movements; the Operator's own charge of 1000 with a partial payment of 100 retained a balance of 900. Tests 103, 108 and 112 returned 204 for the second operator's valid session. Initial setup/MFA/batch-confirmation issues were resolved before continuing.

| Operation | Processed | Skipped | SQL events |
|---|---:|---:|---:|
| CTA-BAJA (105) | 1 | 0 | 1 |
| CTA-MIXTO (106) | 1 | 1 | 1 |
| CTA-NOOP (107) | 0 | 2 | 0 |
| MEM-BAJA (109) | 1 | 0 | 2 |
| MEM-MIXTO (110) | 1 | 1 | 2 |
| MEM-NOOP (111) | 0 | 2 | 0 |

`05_Auditoria_Validacion.sql`, executed in `OrqelithAuthValidacion` against `dbo.AuditoriaAuth`: 6 events for the affected operator, 4 transactions, `EventosNoEsperados=0` for no-op and denied reasons. Membership events include automatic account suspension/reactivation when applicable. Actor, organization, entity, changed fields, reason, previous/new values and API audit correlation (113) were checked. No additional post-restart persistence test or regulatory audit certification is claimed.

## 4. Current security decisions

- JWT 15 minutes; idle 30 minutes; absolute lifetime 8 hours. MFA when applicable at login, not on tenant switching within the same valid session. Five failed password attempts / 15-minute lockout. Do not change these lifetimes without explicit approval.
- Rotating refresh with persisted hash, browser HttpOnly/SameSite Strict, Secure under production HTTPS. Access JWT in memory; sessionStorage/localStorage retain non-secret session identifiers and handles, not JWT or refresh credentials. JSON refresh transport is for non-browser Development clients only. Auth validates session and context; temporary dependency failure returns 503 rather than false revocation.
- AdministradorGlobal manages global administration; even Global needs a selected tenant for business operations. AdministradorEmpresa manages only authorized operators, not other administrators or global account status. Operator has explicit permissions; Consulta has explicit read permissions (clientes.read, cobros.read, pagos.read when assigned), no writes or administration. Cobros/Pagos also applies ownership scope to Operator/Consulta. The tested catalog does not grant a nonexistent `clientes.write`. UI is not a substitute for API policy.
- Batches return HTTP 200 with `procesados` and `omitidos`; already-satisfied states do not trigger modifications, audit or revocation for that operation. Automatic loss-of-access suspension is distinct from manual suspension. Global administrative audit records actor, entity and correlation. Security-attempt logging is separate from mutation history.
- Configurable per-IP, per-process rate limits: Auth 600/min, Clientes/Cobros 300/min, login 10/min, refresh 60/min, context 30/min. Tune using measured traffic and trusted proxy configuration; do not weaken limits to resolve setup errors.
- MFA Data Protection, 30-minute password recovery/initial activation, 24-hour email confirmation, CSP and CI/scanning flows are documented in [Hardening](SECURITY-HARDENING.md). Their existence does not prove each control was verified in real infrastructure.

## 5. Mandatory pre-production checklist

| Control | Verification/action still required |
|---|---|
| Transport and proxy | Real HTTPS, certificates, HSTS, explicit CORS origins, trusted forwarded headers, Secure cookies, CSRF/Origin/Fetch Metadata checks, no credential logging. |
| CSP and browser | Validate enforced policy over HTTPS, navigation, dialogs and refresh; Report-Only is not enforcement. |
| Identity and secrets | Secret manager, least privilege, key rotation, persistent protected MFA key ring; count-only verification of existing-row conversion, backups/restores and restart. |
| Mail | Keep disabled until provider configured; test real delivery, expiry, confirmation, recovery and resistance to timing/error-based SMTP enumeration; consider decoupling delivery. |
| Rate limits and resilience | Check 429, 503 and recovery in isolation, NAT and multiple-instance limits; preserve approved session policy. |
| SQL and operations | Test migrations on fresh/backed-up upgrades, least privilege, encryption, backups with verified restores, monitoring and alerts. Snapshot validation is not migration application. |
| Publication and CI | Diff/secret/history review, Gitleaks, CodeQL when enabled, exact-commit CI, branch protection, backend/frontend evidence; do not assume hosted runs passed. |
| Additional testing | Load, independent security, accessibility and operational acceptance appropriate to deployment; WAF/RLS/SIEM and other infrastructure decisions are not claimed as implemented. |

Previously approved functional and targeted tests should not be repeated by default; run focused regressions when code or configuration changes. No new migration is needed for this documentation or the final State selector visual adjustment (developer-confirmed, followed by successful build and tests). The original project, GitHub and external projects are outside this documentation update.
