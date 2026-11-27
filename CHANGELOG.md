# Changelog / Historial de cambios

## Unreleased — Phase 4 hardening / Endurecimiento Fase 4

- ORQ-AUD-009: propagate the request cancellation token only through commercial read endpoints, service and repository queries; preserve existing non-cancelable calls in writes and financial transactions. Request-abort cancellation matching the request token is not written as a ProblemDetails error. Conciliation already propagates cancellation and is unchanged. Added controller/service, SQL and middleware regression coverage; execution pending. / Se propaga la cancelación únicamente en consultas comerciales de lectura; las escrituras y transacciones financieras conservan llamadas no cancelables. La cancelación por desconexión que coincide con el token de la solicitud no genera ProblemDetails. Conciliación ya propaga cancelación y no cambia. Pruebas de controlador, servicio, SQL y middleware añadidas; ejecución pendiente.

- ORQ-AUD-007: run existing Clientes and Cobros SQL integration scenarios against schemas created by the real EF Core migrations, assert model consistency and migration history, and keep cleanup within the isolated database lifecycle. No production code, migration or CI workflow changes; execution pending. / Se ejecutan los escenarios SQL existentes de Clientes y Cobros sobre esquemas creados mediante migraciones reales de EF Core, con comprobación del modelo e historial y limpieza de bases aisladas. Sin cambios en código de producción, migraciones ni workflows; ejecución pendiente.

- ORQ-AUD-006: complete obsolete non-auth HTTP requests without delivering their errors to local or global handlers, using the existing session/context comparison. Preserve auth endpoint handling and current-context retries. Added interceptor regression tests; execution pending. / Se descartan errores de solicitudes HTTP obsoletas ajenas a autenticación mediante la comparación existente de sesión y contexto. Se conservan los endpoints de autenticación y los reintentos del contexto vigente. Pruebas de regresión añadidas; ejecución pendiente.

- ORQ-AUD-005: apply the existing Clientes HTTP timeout across headers and response body, preserving caller cancellation and dependency errors. Added regression tests for delayed headers, delayed body and caller cancellation. Execution pending. / Se aplica el timeout HTTP existente de Clientes a cabeceras y cuerpo, conservando la cancelación del solicitante y los errores de dependencia. Pruebas de regresión para cabeceras y cuerpo lentos y cancelación del solicitante; ejecución pendiente.

- ORQ-AUD-001: normalize financial idempotency UUIDs to lowercase D format before lookup and persistence; reject empty UUIDs and inputs over 128 characters. Existing canonical keys remain compatible. Before rollout, check all target databases for noncanonical, empty or duplicate keys; stop on findings. No schema or historical data changes. / Normalización de UUID de idempotencia financiera antes de consultar y guardar; se rechazan UUID vacíos y entradas de más de 128 caracteres. Verificar claves existentes en cada base antes de desplegar, detenerse si hay hallazgos. Sin cambios de esquema ni datos históricos.
- Regression tests cover equivalent UUID representations, conflicts with changed payload, persisted keys and single charge/payment/outbox event. Execution pending. / Pruebas de regresión de formatos equivalentes, conflictos por contenido distinto, persistencia y unicidad del cobro, pago y evento Outbox; ejecución pendiente.

- ORQ-AUD-004: preserve full customer names up to 241 UTF-16 code units in charges; shared existing customer field limits and additive Cobros migration with guarded downgrade. / Se conserva el nombre completo de hasta 241 unidades UTF-16 en cobros; límites existentes compartidos y migración de Cobros con reversión protegida.
- Added customer validation, charge creation and isolated SQL upgrade/downgrade regression tests. Execution and release acceptance pending. / Pruebas de validación, creación de cobros y migración/reversión SQL aislada añadidas; ejecución y aceptación pendientes.

## Unreleased — 2026-11-27 — Phase 3 local validation / Validación local

- Organization-level module admission, enterprise units and branch assignments; personal accounts and independent personal space. / Admisión modular por organización, unidades y asignaciones de sucursal; cuentas y espacio personal independiente.
- Administrative approvals with up to two stages and linked reissue; no financial operation execution. / Aprobaciones de hasta dos etapas y reemisión vinculada, sin ejecución financiera.
- Granular payment permissions, reconciliation and transactional payment outbox; broker and publisher deferred. / Permisos granulares, conciliación y Outbox transaccional; broker y publicador aplazados.
- Emerald standard: muted page/surfaces, one table header, unified dialog titles/icons and module card headers; visual approval. / Estándar Emerald aprobado: fondos suaves, una cabecera por tabla, modales e iconos uniformes, tarjetas de módulos.
- Code formatting, Release/Angular builds, 260 non-SQL xUnit + 104 Vitest passed; 450 source hashes matched after transfer to validation. Permanent Prettier settings confirmed. / Formato, compilaciones, 364 pruebas aprobadas y 450 hashes coincidentes tras traslado; Prettier permanente confirmado.
- No new migration or dependency version change for formatting. / Sin nuevas migraciones ni cambios de versiones por formato.
- HS256 restriction, 4 new JWT tests, 49 security regression tests, dependency audits, 386-file original transfer and 30/30 migrations completed. / Restriccion HS256, pruebas JWT, regresion de seguridad, auditorias de dependencias, traslado y migraciones completados.
- [Testing EN](docs/TESTING.md) · [Pruebas ES](docs/TESTING.es.md)

## Historical entries / Entradas históricas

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


## Documentation review — 2026-11-27 / Revisión documental

- Phase 3 administrative closure: PR #10 merged (`400adab`), 368 cumulative tests, 49 focused regression tests (not additive), 30/30 original migrations, executed CI checks passed. / Fase 3 integrada; controles ejecutados aprobados.
- Bilingual manual setup, configuration, Global bootstrap, structure, backup and Postman guides; static route matrix. / Guías bilingües, instalación manual, variables, Global, estructura, respaldos y Postman.
- SMTP not required; administrative activation; consolidated collection with isolated-local confirmation. / SMTP no requerido; activación administrativa y colección consolidada.
- Pending: clean Windows/SQL and Postman execution, manual 110–112 evidence, SQL restore test, skipped CodeQL and production controls. / Pendiente ejecución limpia, evidencia, restauración y producción.
- No runtime source or schema changes in this review. / Sin cambios de código funcional ni esquema.
