## Unreleased — November 25 local acceptance / Aceptación local 25 de noviembre

- Developer-confirmed final State selector correction, followed by successful lint/build and automated tests. / Corrección final del selector Estado confirmada, seguida de lint/build y pruebas correctas.
- 173/173 xUnit + 52/52 Vitest = 225/225; zero failed or skipped. / Cero fallidas u omitidas.
- Targeted API acceptance and SQL audit: six expected mutation events, four transactions, zero unexpected events for checked reasons. / Aceptación API y auditoría SQL: seis eventos, cuatro transacciones, cero inesperados para motivos verificados.
- Prior NuGet/npm audits (201-test run) found no vulnerable dependencies. / Auditorías previas sin vulnerabilidades detectadas.
- Idempotent refresh delivery recovery after interrupted rotation, bounded to 15 seconds with a second HttpOnly proof cookie; 19 new Auth tests and 5 Vitest tests. / Recuperación idempotente de entrega tras rotación interrumpida, ventana de 15 segundos y segunda cookie HttpOnly; 19 pruebas Auth y 5 Vitest nuevas.
- Existing MFA data upgrade: two protected and verified records, zero pending; existing authenticator retained. / Actualización MFA de instalación existente: dos registros protegidos y verificados, cero pendientes; autenticador conservado.
- [Evidence EN](docs/ACCEPTANCE-2026-11-25.md) · [Evidencia ES](docs/ACCEPTANCE-2026-11-25.es.md). Production and hosted CI verification remain pending. / Producción y CI remoto pendientes de verificación.

## Security portfolio hardening — integration candidate

- Configurable limits in every API and fail-closed dependency handling; dedicated recovery token provider.
- Purpose-bound MFA encryption and verified offline data conversion.
- Angular CSP; Git history scanning, CodeQL, TRX evidence and expanded cross-tenant tests.
- Bilingual security and Postman updates. No hosted CI result or production certification claimed.

# Changelog

## Unreleased — organization administration and hardening

- Organization profiles, membership administration, transactional creation, suspension, audit and concurrency.
- Context-bound JWT validation in business services.
- Browser HttpOnly refresh cookies, origin checks, per-account login serialization and configurable rate limits.
- Shared Emerald UI, typed organization contracts, frontend form and navigation improvements.
- Postman cookie scenarios, deployment and retention guidance, dependency audit and additional tests.
- Acceptance pending full SDK, Angular and isolated SQL execution.

## Unreleased — enterprise state and Emerald UI regression fixes

- Shared responsive list filters, search selectors, action menus, birth date calendar and corporate notifications.
- Global-only transactional organization state batches and read-only impact preview, with row-version checks.
- Persist organization-induced account suspension separately from manual disablement; retain individual membership flags.
- Revocation of affected sessions, recovery of eligible accounts and audit trail.
- Additive migration `20261124040000_SuspensionEmpresarial`; validation-only deployment first.
- SDK/SQL and Angular integration acceptance pending execution on the target environment.

## Unreleased — November 25 validation-only corrections

- Replace native in-app discard confirmation with a corporate Angular dialog; close shared autocomplete after selection and avoid dialog autofocus on selectors.
- Return processed/skipped counts for user and membership batches; skip unchanged states without updates, false audit events or session revocation. Preserve authorization, transactional rollback, suspension semantics and duplicate-assignment conflicts.
- Balance audit filters; clarify suspension values and missing profile location. No schema or dependency changes.
- Pending target SDK, SQL, Angular and directed browser regression validation.
