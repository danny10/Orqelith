# Security and authorization

Current specification: [Security hardening](SECURITY-HARDENING.md), [organization administration](API.md), [tenant boundaries](SECURITY-MULTITENANCY.md).

Identity, authorization, cookies, MFA data upgrade, session limits, CSP, rate limits, dependency and secret scanning, and verifiable test evidence are described in the current hardening guide. Public registration remains disabled and commercial access requires an organization context. No deployment certification is claimed.

## Session and authorization controls

15-minute JWT, 30-minute inactivity and 8-hour absolute session; MFA mandatory for Global and at session start when enabled. Rotating HttpOnly refresh and in-memory access token. Each service validates context and permissions; branch assignment grants no privileges. Module admissions may be paused without revoking authorized existing operations. Personal accounts and private space are separate from memberships. Approval decisions do not execute payments. Payments require idempotency and transactional persistence. See [testing](TESTING.md). Dependency audits and secret scanning are part of validation; review the results for the relevant revision. Headers and production configuration require verification in their target environment; rate limits must be tuned before production to avoid false positives.

## JWT cryptographic validation

All three services use the shared OrqelithCommon configuration.
The legacy local mode explicitly restricts signing and validation to HS256. RS256 can be activated with a configured public-key ring and exact `kid` selection; temporary HS256 validation has an explicit UTC cutoff. After cutover the validators use only public keys. Tests cover legacy and new signatures, invalid algorithms, unknown keys, rotation and refresh-delivery compatibility; automated transition tests are included in local validation; actual RS256 activation remains deferred. See [the transition procedure](SECURITY-HARDENING.md#jwt-transition-and-key-rotation).

## MFA recovery-code audit

Successful recovery-code consumption creates `MFA_RECOVERY_CODE_USED` in Auth audit with user ID, UTC date and correlation. Consumption and event are saved in the same transaction; a persistence failure rolls both back and issues no session. No code, hash or token is recorded. Normal TOTP, invalid and replayed codes do not create this event. SMTP is not required; PF-04 targeted results are documented in [testing](TESTING.md).

## Email and administrative activation

SMTP and Mailpit are not installation prerequisites. The `SmtpEmailDelivery` adapter exists, but `Mail:SecurityFlowsEnabled` defaults to false; local SMTP delivery and password recovery were verified in an isolated environment. An external provider and STARTTLS have not been verified and are deferred. Do not enable this flag in the working installation to repeat tests. First Global is created offline; enterprise/personal accounts use administrative activation (`enviarInvitacion=false`), initial password and mandatory password change. Confirmation delivery, invitation resend and reset reject calls while mail is disabled. Confirmation endpoint validates Identity tokens; invalid token returns 401. Never invent tokens or modify SQL. Future mail enablement requires a provider, private config, TLS, verified sender and end-to-end tests; out of scope. `--dev-confirm-email` is a Development-only offline utility, not a public API or prerequisite for the new flow.
