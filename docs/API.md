> **Current security update:** [Security and acceptance guide](SECURITY-HARDENING.md). Includes general rate limiting, CSP, 30-minute recovery, 24-hour email confirmation, MFA data protection, Gitleaks, CodeQL and CI evidence. Conflicting historical instructions are superseded.

# HTTP API reference

> **Current update:** [Organization administration](ORGANIZACIONES_ADMIN.md). This specification supersedes historical public registration, recent-MFA, Postman and unscoped global-access workflows.


> **List contract update:** commercial list endpoints accept `POST` with a JSON body; pagination, search and sorting are not sent through URL query parameters. Resource-by-ID GETs, mutations and SignalR are unchanged. See [filter and pagination contracts](PAGINATION_AND_REALTIME.md).
## Conventions

Local development (from `launchSettings.json`): Auth `http://localhost:5101`, Clientes `http://localhost:5102`, Cobros `http://localhost:5103`. Swagger is available at `/swagger` **only in Development**. Each API exposes anonymous `GET /health`; its response reports process availability, not SQL/dependency readiness.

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
| POST | `/api/roles` | Administrator | List configured roles |

### Clientes (`:5102`)
| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| POST | `/api/personas` | Admin / Operator | Create natural or legal person; 201 |
| POST | `/api/personas/listar` | Authenticated | JSON-body list with search, filters and pagination (`tipo:1` or `tipo:2` when needed) |
| GET | `/api/personas/{id}` | Authenticated | Read a person by UUID |
| PUT | `/api/personas/{id}` | Admin / Operator | Update a person |
| POST | `/api/empresas` | Admin / Operator | Create legal person and company details; 201 |
| POST | `/api/empresas/listar` | Authenticated | List legal persons with optional company details |
| GET | `/api/empresas/{id}` | Authenticated | Read company by `Persona.Id` |
| PUT | `/api/empresas/{id}` | Admin / Operator | Update company and legal-person details; document ID unchanged |

### Cobros (`:5103`)
| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| POST | `/api/cobros` | Admin / Operator | Create charge; `Idempotency-Key` required; 201 |
| GET | `/api/cobros/{id}` | Authenticated | Read within organization and permission; Operator/Consulta owner-scoped |
| POST | `/api/cobros/listar` | Authenticated | JSON-body paginated charge list with optional `personaId` filter and tenant-scoped authorization |
| PUT | `/api/cobros/{id}` | Admin / Operator | Update description/due date only while pending |
| POST | `/api/cobros/{cobroId}/abonos` | Admin / Operator | Record partial payment; `Idempotency-Key` required |
| POST | `/api/cobros/{cobroId}/pagos` | Admin / Operator | Pay full outstanding balance; `Idempotency-Key` required |
| GET | `/api/cobros/{cobroId}/saldo` | Authenticated | Total, amount paid and outstanding balance |
| POST | `/api/cobros/{cobroId}/movimientos` | Authenticated | Filtered/paginated history in JSON (default 20, maximum 100) |

## DTO and validation notes

- **Commercial concurrency (E1-P1):** Persons, Companies and Charges response DTOs include `rowVersion` (8-byte Base64). All three PUTs require the read version; Company additionally requires `empresaRowVersion`, explicitly `null` only when the detail does not exist. Missing/invalid: 400; conflict: 409 ProblemDetails, without automatic retry. The write contract breaks older consumers that omit versions. See [commercial concurrency](CONCURRENCY-COMMERCIAL.md).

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

See [Security](SECURITY.md) for the current authorization boundaries and [Data model](DATA-MODEL.md) for enum meanings.


## Secure session transport and acceptance
See [hardening and acceptance](HARDENING.md). JSON refresh is Development-only for non-browser clients; Angular uses an HttpOnly cookie.

## Phase 3 contracts

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/modulos/actual` | Catalog and context capabilities |
| PUT | `/api/modulos/{code}/admision` | Pause/resume admissions; authorized administration |
| GET | `/api/modulos/admision/{code}` | Admission check with create permission |
| GET, POST | `/api/estructura/unidades` | List and create units |
| PUT | `/api/estructura/unidades/{id}` | Update unit |
| GET | `/api/estructura/sucursales/{sucursalId}/asignaciones` | List assignments |
| PUT | `/api/estructura/sucursales/{sucursalId}/asignaciones/{usuarioId}` | Assign/revoke according to DTO |
| GET | `/api/estructura/sucursales/propias` | Own branches |
| GET, POST, PUT | `/api/personal/espacio` | Account private space |
| GET, POST | `/api/personal/cuentas` | List and create (authorized Global) |
| PUT | `/api/personal/cuentas/{id}/estado` | Personal account state |
| GET | `/api/flujos/reglas; /api/flujos/solicitudes; /api/flujos/responsables` | Lists by context/policy |
| PUT | `/api/flujos/reglas` | Save rule, administration |
| POST | `/api/flujos/solicitudes` | New request or linked reissue (`origenSolicitudId`, `origenVersion`) |
| PUT | `/api/flujos/solicitudes/{id}/decision` | Approve, reject, cancel or reassign by permission |
| GET | `/api/cobros/{cobroId}/conciliacion` | Reconciliation; admin and CobrosRead/PagosRead permissions |

New administrative lists may use GET query parameters (`pagina`, `tamanoPagina`, etc.). DTOs and Development Swagger are authoritative for fields, validation and responses; no universal response envelope is promised. `404` can represent an out-of-scope resource; `429` follows rate-limit policies.


## Current references

[Setup](SETUP.md) · [Project structure](PROJECT-STRUCTURE.md) · [Postman](POSTMAN.md) · [HTTP route inventory](API-ROUTES.md) · [Backup and recovery](BACKUP-RECOVERY.md).

Real mail delivery pending; SMTP is not required. The setup and administrative activation guide supersede older instructions. PR #10 merged; new Postman review pending execution.
