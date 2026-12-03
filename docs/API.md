# HTTP API reference

This guide explains contracts, permissions and behavior; see [API-ROUTES](API-ROUTES.md) for the complete route inventory.

## Conventions

Local development (from `launchSettings.json`): Auth `http://localhost:5101`, Clientes `http://localhost:5102`, Cobros `http://localhost:5103`. Swagger is available at `/swagger` **only in Development**. Each API exposes anonymous `GET /health` (process liveness) and `GET /health/ready` (dependency readiness). Liveness does not establish SQL/dependency readiness.

Unless explicitly marked **Public**, routes require `Authorization: Bearer <ACCESS_TOKEN>`. Current roles include `AdministradorGlobal`, `AdministradorEmpresa`, `Operador` and `Consulta`, subject to specific permissions and a validated organization context. Public registration is disabled (403). Personal accounts are provisioned by an authorized Global administrator.

### Auth (`:5101`)
| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | Public | Public registration disabled; 403 |
| POST | `/api/auth/login` | Public | Exchange email/password for JWT + refresh token |
| POST | `/api/auth/refresh` | Public | Rotate refresh token |
| GET | `/api/auth/session/validate` | Authenticated | Active session check; 204/401 |
| POST | `/api/auth/sessions` | Authenticated | List the caller’s sessions |
| POST | `/api/auth/logout` | Authenticated | Revoke current session; 204 |
| POST | `/api/auth/logout-all` | Authenticated | Revoke all own sessions; 204 |
| DELETE | `/api/auth/sessions/{sid}` | Authenticated | Revoke an owned session; 204 |
| GET | `/api/usuarios/me` | Authenticated | Current user's profile |
| POST | `/api/roles` | `usuarios.manage`  | List configured roles |

### Clientes (`:5102`)

`clientes.read` and `clientes.write` require an administrative role and authorized context. Operator and Consulta receive 403 even with a legacy grant. The reduced charge reference is `GET /api/personas/{id}/cobro` with `cobros.create`; it is not general customer access.
| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| POST | `/api/personas` | `clientes.write`  | Create natural or legal person; 201 |
| POST | `/api/personas/listar` | `clientes.read`  | JSON-body list with search, filters and pagination (`tipo:1` or `tipo:2` when needed) |
| POST | `/api/personas/buscar` | `clientes.read`  | Read a person by UUID |
| PATCH | `/api/personas/{id}` | `clientes.write`  | Update a person |
| POST | `/api/empresas` | `clientes.write`  | Create legal person and company details; 201 |
| POST | `/api/empresas/listar` | `clientes.read`  | List legal persons with optional company details |
| POST | `/api/empresas/buscar` | `clientes.read`  | Read company by `Persona.Id` |
| PATCH | `/api/empresas/{id}` | `clientes.write`  | Update company and legal-person details; document ID unchanged |

### Cobros (`:5103`)
| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| POST | `/api/cobros` | `cobros.create`  | Create charge; `Idempotency-Key` required; 201 |
| POST | `/api/cobros/buscar` | `cobros.read`  | Read within organization and permission; Operator/Consulta owner-scoped |
| POST | `/api/cobros/listar` | `cobros.read`  | JSON-body paginated charge list with optional `personaId` filter and tenant-scoped authorization |
| PATCH | `/api/cobros/{id}` | `cobros.update`  | Update description/due date only while pending |
| POST | `/api/cobros/{cobroId}/abonos` | `pagos.abono`  | Record partial payment; `Idempotency-Key` required |
| POST | `/api/cobros/{cobroId}/pagos` | `pagos.total`  | Pay full outstanding balance; `Idempotency-Key` required |
| GET | `/api/cobros/{cobroId}/saldo` | `pagos.read`  | Total, amount paid and outstanding balance |
| POST | `/api/cobros/{cobroId}/movimientos` | `pagos.read`  | Filtered/paginated history in JSON (default 20, maximum 100) |

## DTO and validation notes

- **Commercial concurrency:** Persons, Companies and Charges response DTOs include `rowVersion` (8-byte Base64). All three PATCH requests require the read version; Company additionally requires `empresaRowVersion`, explicitly `null` only when the detail does not exist. Missing/invalid: 400; conflict: 409 ProblemDetails, without automatic retry. The write contract breaks older consumers that omit versions. See commercial concurrency.

- `RegisterDto`: `nombreCompleto`, `email`, `password` (Identity password policy: min 12; upper/lower/digit/symbol).
- `CreatePersonaDto`: `tipoPersona` (1 natural; 2 legal), `tipoDocumento`, `numeroDocumento`, `email`, and natural `nombres` + `apellidos` **or** legal `razonSocial`; other contact fields optional.
- `CrearEmpresaDto`: `tipoDocumento` (default `NIT`), `numeroDocumento`, `razonSocial`, `email`; optional details: `nombreComercial`, `representanteLegal`, `actividadEconomicaCiiu`, `matriculaMercantil`, `digitoVerificacion`.
- `CreateCobroDto`: `personaId` (UUID), `tipoCobro` (1 individual; 2 business), `descripcion`, `valorTotal`, `moneda` (`COP` only), `fechaVencimiento` (`YYYY-MM-DD`). `valorTotal` must be positive and have up to two decimal places.
- `RegistrarPagoDto`: `monto`, `metodoPago`, optional `referencia`, `observacion`. The amount is positive with up to two decimals. An installment must be **less** than outstanding balance; a full payment must equal outstanding balance.
- `Idempotency-Key`: new UUID per distinct charge/payment request. Reuse with the same request returns the saved result; reuse with different content produces `409 Conflict`. The key is scoped by organization and user; charge and payment records use separate persistence. The server normalizes valid UUIDs to lowercase `D` format; missing, zero, invalid or over-128-character values are rejected (400). Reuse the same key for an uncertain operation retry.
- Enums are serialized as **numbers** by the default JSON serializer used in this snapshot. JSON property names are camelCase under ASP.NET Core defaults.

### Illustrative requests (replace placeholders)

```http
POST /api/cobros HTTP/1.1
Authorization: Bearer <ACCESS_TOKEN>
Idempotency-Key: 11111111-1111-4111-8111-111111111111
Content-Type: application/json

{"personaId":"22222222-2222-4222-8222-222222222222","tipoCobro":1,"descripcion":"Sample service","valorTotal":100000.00,"moneda":"COP","fechaVencimiento":"2026-12-31"}
```

```http
POST /api/cobros/<COBRO_UUID>/abonos HTTP/1.1
Authorization: Bearer <ACCESS_TOKEN>
Idempotency-Key: 33333333-3333-4333-8333-333333333333
Content-Type: application/json

{"monto":25000.00,"metodoPago":"TRANSFERENCIA","referencia":"SAMPLE-REF"}
```

## Response and error formats

Some successful controller actions wrap results in `{ "success": true, "message": "...", "data": ... }`. Typical statuses: 200 queries/updates/payments, 201 resource creation; 400 validation/business rule; 401 unauthenticated/invalid credentials; 403 insufficient role; 404 missing or non-owned charge; 409 duplicate/conflicting state; 429 applicable rate limit; 502 Clientes dependency error; 500 unexpected server error. ASP.NET validation and authentication errors may use their own framework-generated response format.

Handled application exceptions use `application/problem+json` with `status`, `title`, `detail`, `instance` and `traceId`; the response header `X-Trace-Id` contains the request trace identifier. Internal exceptions do not expose their stack traces in the HTTP response.

See [Security](SECURITY-HARDENING.md) for the current authorization boundaries and [Data model](DATA-MODEL.md) for enum meanings.

## Secure session transport and acceptance
See [hardening and acceptance](SECURITY-HARDENING.md). JSON refresh is Development-only for non-browser clients; Angular uses an HttpOnly cookie.

## Administrative and commercial module contracts

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/modulos/actual` | Catalog and context capabilities |
| PATCH | `/api/modulos/{code}/admision` | Pause/resume admissions; authorized administration |
| GET | `/api/modulos/admision/{code}` | Admission check with create permission |
| POST | `/api/estructura/unidades/listar`, `/api/estructura/unidades` | List and create units |
| PATCH | `/api/estructura/unidades/{id}` | Update unit |
| POST | `/api/estructura/sucursales/{sucursalId}/asignaciones/listar` | List assignments |
| PATCH | `/api/estructura/sucursales/{sucursalId}/asignaciones/{usuarioId}` | Assign/revoke according to DTO |
| POST | `/api/estructura/sucursales/propias/listar` | Own branches |
| GET, POST, PATCH | `/api/personal/espacio` | Account private space |
| POST | `/api/personal/cuentas/listar`, `/api/personal/cuentas` | List and create (authorized Global) |
| PATCH | `/api/personal/cuentas/{id}/estado` | Personal account state |
| POST | `/api/flujos/reglas/listar`; `/api/flujos/solicitudes/listar`; `/api/flujos/responsables/listar` | Lists by context/policy |
| POST, PATCH | `/api/flujos/reglas` | Create (201, no version) or update (200, with version); administration |
| POST | `/api/flujos/solicitudes` | New request or linked reissue (`origenSolicitudId`, `origenVersion`) |
| PUT | `/api/flujos/solicitudes/{id}/decision` | Approve, reject, cancel or reassign by permission |
| GET | `/api/cobros/{cobroId}/conciliacion` | Reconciliation; admin and CobrosRead/PagosRead permissions |

The administrative lists above use POST with JSON filters (`pagina`, `tamanoPagina`, etc.). DTOs and Development Swagger are authoritative for fields, validation and responses; no universal response envelope is promised. `404` can represent an out-of-scope resource; `429` follows rate-limit policies.

## Current references

[Setup](SETUP.md) · [Project structure](ARCHITECTURE.md#repository-structure) · [Postman](../postman/TESTING-GUIDE.md) · [HTTP route inventory](API-ROUTES.md) · [Backup and recovery](BACKUP-RECOVERY.md).

## Organization administration

Auth owns organizations, memberships, identities, sessions and administrative audit. Organizations are tenants, not the customer companies in Clientes. Global administrators manage every organization, including inactive ones, but **all business reads and writes require a selected active tenant**. Company administrators manage their own corporate profile and non-privileged memberships; operators and Consulta receive a restricted, read-only organization projection. The legacy Administrador role grants no new privileges. Global can enter/leave tenant context without logging out. Multiple memberships use an authorized tenant selector.

Global organization list supports paging, searching name/legal name/tax identifier/email, status/country/city/currency/identifier-type filters, sort and summary counts. Creation provisions one or more new company administrators and saves memberships/audit in one transaction. Existing accounts are assigned in the separate user management view. Existing linked accounts must be active and non-global, with confirmed email or administrative access enabled, subject to the service’s current checks and explicit linking confirmation. Public registration is rejected (403); business accounts without an active membership in an active organization cannot sign in and are not deleted. Business context requires an active account with either confirmed email or administrative activation (`AccesoHabilitado`), as well as eligible membership and role. While the mandatory password change is pending, no business roles or context are issued. If neither email confirmation nor administrative activation is present, no business context is issued. A single eligible active membership selects context automatically; multiple memberships require authorized selection. Global administrators and personal accounts follow their separate access rules. Invitation email follows commit; a failed delivery is reported separately, not a rollback of the persisted account. Business roles may enable MFA voluntarily; the Global Administrator must configure MFA before accessing administration. Account email confirmation and MFA setup remain available outside business context.

Organization profile includes legal/trading name, country/type/number tax identification, corporate email/phone, HTTPS website/logo URL, address, region, postal code, legal representative, currency, time zone and locale. New fields are nullable for old data. Advanced billing and logo binary storage are deferred. A unique filtered index covers country, identifier type and normalized number. Updates and state changes require Base64 SQL Server RowVersion; stale writes return 409. Suspend revokes affected sessions and denies business calls without changing individual user/membership flags. Reactivation never restores revoked tokens. Global maintains global access. Membership changes revoke user sessions and protect the final company administrator. No exposed global-role promotion/deletion endpoint.

### Routes and contracts

Base `/api/organizaciones`: `POST /listar` (global; pagina,tamanoPagina,ordenCampo,ordenDireccion,busqueda,activa,pais,ciudad,moneda,tipoIdentificacion); `POST /` (datos,administradores[],activa); `GET /{id}` or `/actual`; `PATCH /{id}` (datos,rowVersion); `PATCH /{id}/estado` (activa,motivo,rowVersion); `POST /{id}/usuarios/listar`; `POST /{id}/usuarios` (usuario,rol,permisos); `PATCH /{id}/usuarios/{usuarioId}` (rol,permisos,activa,membresiaVersion); `POST /{id}/usuarios/{usuarioId}/invitacion`; `POST /auditoria/listar` (organizacionId,actorId,accion,entidad,desdeUtc,hastaUtc); `POST /mias`. All protected. Admin creation accepts email,nombreCompleto,password,vincularExistente,enviarInvitacion. JSON property names are camelCase. See the [Postman guide](../postman/TESTING-GUIDE.md) for examples.

Auth: `POST /api/auth/contexto/{id}` and `POST /api/auth/contexto/salir` (global only), body `{}`; both rotate credentials. New `ctx` claim identifies context generation, survives refresh and changes on enter/exit, preventing reuse of a previous JWT after reentering. Legacy tokens without ctx need a new login. Session ID, original start and absolute expiry remain unchanged. JWT 15m; actual inactivity 30m; absolute 8h; 5 incorrect password/MFA attempts lock for 15m; missing required MFA code does not increment failures. MFA proof remains for a valid session, not a rolling 60-minute window. Auth revalidates sessions, roles and tenant permissions; business services fail closed. Existing SignalR notifications revalidate recipients and periodically monitor sockets. Already in-flight requests require concurrency testing; do not equate revocation with cancellation of arbitrary work already authorized.

Audit reuses AuditoriaAuth and records entity/id, before/after, changed fields, reason and transaction correlation without credentials or tokens. RowVersion is excluded from audit snapshots. Organization state and administrative events are committed together. This is application audit, not tamper-proof compliance storage. Operational hardening, privacy-aware IP capture, centralized log retention and secret storage require deployment decisions.

## Filtered list contracts

The lists below use **POST with JSON bodies** for filters, page and ordering. Exact commercial reads use POST `/buscar` with `{"id":"UUID"}` and return a one-item `data` array, or 404 when not found or out of scope. Commercial writes use PATCH with a version. See [API routes](API-ROUTES.md).

| Service | Method/path | Optional JSON filter fields | Allowed ordering |
|---|---|---|---|
| Clientes | `POST /api/personas/listar` | `texto`, `tipo`, `tipoDocumento`, `numeroDocumento`, `email`, `activo` | `fechaCreacionUtc`, `nombres`, `numeroDocumento`, `email`, `activo` |
| Clientes | `POST /api/empresas/listar` | `texto`, `tipoDocumento`, `numeroDocumento`, `email`, `activo` | `fechaCreacionUtc`, `razonSocial`, `numeroDocumento`, `email`, `activo` |
| Cobros | `POST /api/cobros/listar` | `personaId`, `texto`, `estado`, `tipoCobro`, `valorMinimo`, `valorMaximo`, `vencimientoDesde`, `vencimientoHasta` | `fechaCreacionUtc`, `fechaVencimiento`, `valorTotal`, `saldoPendiente`, `estado`, `nombreCliente` |
| Cobros | `POST /api/cobros/{cobroId}/movimientos` | `tipoMovimiento`, `metodoPago`, `montoMinimo`, `montoMaximo`, `desdeUtc`, `hastaUtc` | `fechaCreacionUtc`, `monto`, `metodoPago` |
| Auth | `POST /api/organizaciones/listar` | `busqueda`, `activa`, `pais`, `ciudad`, `moneda`, `tipoIdentificacion` | `nombre`, `creadaUtc`, `activa` |
| Auth | `POST /api/organizaciones/mias` | `nombre`, `rol` | `nombre`, `rol` |
| Auth | `POST /api/organizaciones/auditoria/listar` | `accion`, `actorId`, `desdeUtc`, `hastaUtc` | `creadaUtc`, `accion` |
| Auth | `POST /api/roles` | `nombre` | `nombre` |
| Auth | `POST /api/auth/sessions` | `desdeUtc`, `hastaUtc` | `fechaCreacionUtc`, `expiraUtc` |

All bodies may include `pagina` (default 1), `tamanoPagina` (default 20, maximum 100), `ordenCampo` (optional, strictly allowlisted per list), `ordenDireccion` (`asc` or `desc`). Filter values are **flat properties**, not nested under `filtros`. Date-only values use `YYYY-MM-DD`; timestamps use ISO 8601. Enum values use their standard numeric JSON form.

Example:
```http
POST /api/personas/listar
Content-Type: application/json
```
```json
{"pagina":1,"tamanoPagina":20,"texto":"Sample","activo":true,"ordenCampo":"nombres","ordenDireccion":"asc"}
```

Filtering and tenant restrictions run **in SQL before count, ordering and pagination**. The tenant is never client selectable; it comes from the validated authenticated context and EF query filters. Clients and charges retain their `success/message/data` envelope. Auth tenant/audit lists return pagination directly; role/session lists retain the API response envelope.

## SignalR live invalidations

Clients: `/hubs/tenant` on the Clientes service. Payments: `/hubs/tenant` on Cobros. The client listens for `entity.changed`, with `{tipo, id, accion, fechaUtc}`. Types: `persona.changed`, `empresa.changed`, `cobro.changed`, `pago.changed`. A payment event's ID refers to the affected cobro.

The hub is read-only; users cannot join arbitrary groups. Tenant is derived from a **validated JWT** (`org_id`) and the active Auth session, never from client-supplied tenant IDs. Each recipient is checked again via Auth **before every delivery**, including dynamic permissions and revocation; revoked sockets are aborted. JWT expiry also closes the connection. No private records are broadcast. SQL operations commit before event publishing; delivery is best-effort and not part of the business transaction.

The future commercial Angular client should use `@microsoft/signalr` with `accessTokenFactory`, `withAutomaticReconnect()`, and an initial POST-list/re-sync on reconnection, preserving pagination and filters. Browsers may send tokens in the `access_token` query parameter on `/hubs/tenant`: ensure reverse proxies never log that query string. Multiple replicas require a distributed SignalR scale-out solution and further load tests.

## Commercial optimistic concurrency

- Persona, Empresa and Cobro have SQL Server generated `ROW_VERSION rowversion NOT NULL`. It is an opaque token, not a date, business order or permission. Read/create DTOs and lists return eight-byte Base64 tokens. Person and Charge PATCH requests require `rowVersion`; Company PATCH also requires `empresaRowVersion`, explicitly `null` only when its detail was absent at read time. Creates do not require versions.
- After reading the authorized resource using existing organization, owner and permission checks, services compare the submitted version with the loaded one. Tracked EF entities retain the original concurrency value and include it in the UPDATE; `DbUpdateConcurrencyException` becomes HTTP 409. Company saves Person, Company and audits in one SaveChanges; legacy detail insertion races also return 409. Neither row is partially committed.
- Charge `ExecuteUpdateAsync` retains organization, owner and Pending-state predicates, adds version equality and checks affected rows. Audit and reading the resulting version occur within the transaction before commit. Payments retain conditional balance, idempotency and Outbox; no payment writes or cancellation behavior change. SQL Server changes the charge version when a payment updates the row.
- Invalid request: 400. Unauthorized resource with valid input: 404 (or 401/403 according to policy). Conflict: 409 ProblemDetails. Existing notifications occur only after successful actions. Never disclose unauthorized state or automatically retry with a new token.
- Coordinate consumers of all three PATCH requests. Commercial Angular forms remain planned; future forms keep the originally read token and preserve drafts on 409. Versions and technical IDs must not be visible. Cobros still consumes the reduced Clientes read DTO. The current route inventory records the POST/PATCH contracts.

### Document identity

For CC, CE, PPT, DNI, CURP and NIT, ASCII spaces, dots and hyphens do not distinguish numbers; uppercase ASCII letters and all digits, including leading zeros, are compared. The displayed number is not rewritten and the NIT verification digit remains separate. PP, OTRO and unknown types retain previous semantics. Invalid format returns 400 and a duplicate key within the organization returns 409. No access permission or route changes.

## Administrative optimistic concurrency

- `Membresia.RowVersion`: SQL Server rowversion, eight bytes, Base64 in JSON. Authorized lists return `membresiaVersion`. Direct membership changes, access edits and batch selection require the original token. Duplicate selections are identified by organization and user, not by token. Authorization precedes resource conflict checks.
- Account state: `versiones` maps each selected user GUID to its Identity `ConcurrencyStamp`. Individual account editing retains its existing version. Missing/invalid token: 400; stale token: 409. Existing transactions, last-administrator, access, session revocation and audit checks are retained. Never retry writes automatically with a fresh version.
- Additive Auth migration `20261128020000_ConcurrenciaMembresias` (current migration set: 20 Auth, 8 Clientes and 10 Cobros). Check pending model changes and isolated SQL. Apply migrations to existing databases only with authorization and a verified backup. Downgrade only with a compatible backend and backup; Down drops the token column only.
- Tests: two SQL contexts, ABA (same values but different token), direct/access edits, stale and duplicate batch selections, stale account state, revocation/authorization/atomicity regressions; Vitest verifies HTTP bodies.
- Angular retains rejected non-secret drafts and batch selections for review; stale writes are not automatically replayed.
