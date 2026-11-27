# Security and authorization

Current specification: [Security hardening](SECURITY-HARDENING.md), [organization administration](ORGANIZACIONES_ADMIN.md), [tenant boundaries](SECURITY-MULTITENANCY.md).

Identity, authorization, cookies, MFA data upgrade, session limits, CSP, rate limits, dependency and secret scanning, and verifiable test evidence are described in the current hardening guide. Older ownership-only and public registration flows are superseded. No deployment certification is claimed.


## Phase 3 cutoff

15-minute JWT, 30-minute inactivity and 8-hour absolute session; MFA mandatory for Global and at session start when enabled. Rotating HttpOnly refresh and in-memory access token. Each service validates context and permissions; branch assignment grants no privileges. Module admissions may be paused without revoking authorized existing operations. Personal accounts and private space are separate from memberships. Approval decisions do not execute payments. Payments require idempotency and transactional persistence. See [testing](TESTING.md). Dependency audits on 2026-11-27 detected no known vulnerabilities. Final secret scan reported no leaks; CORS/header and production configuration verification remain pending; rate limits must be tuned before production to avoid false positives.

## JWT cryptographic validation

All three services use the shared OrqelithCommon configuration.
JWT validation explicitly restricts the algorithm to HS256.
Four new tests cover HS256, HS384, HS512 and unsigned tokens.
The targeted security regression passed 49 cases.
Existing signing keys and MFA rules remain unchanged.
