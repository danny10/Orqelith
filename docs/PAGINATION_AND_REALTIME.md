# JSON POST lists, pagination and SignalR

## Filtered list contracts

Existing list operations now use **POST with JSON bodies**, not URL query strings. No duplicate listing endpoints were added. Existing resource-by-ID GETs, health endpoints and creation/update/payment operations remain unchanged.

| Service | Method/path | Optional JSON filter fields |
|---|---|---|
| Clientes | `POST /api/personas/listar` | `texto`, `tipo`, `tipoDocumento`, `numeroDocumento`, `email`, `activo` |
| Clientes | `POST /api/empresas/listar` | `texto`, `tipoDocumento`, `numeroDocumento`, `email`, `activo` |
| Cobros | `POST /api/cobros/listar` | `personaId`, `texto`, `estado`, `tipoCobro`, `valorMinimo`, `valorMaximo`, `vencimientoDesde`, `vencimientoHasta` |
| Cobros | `POST /api/cobros/{cobroId}/movimientos` | `tipoMovimiento`, `metodoPago`, `montoMinimo`, `montoMaximo`, `desdeUtc`, `hastaUtc` |
| Auth | `POST /api/organizaciones/listar` | `nombre`, `activa` |
| Auth | `POST /api/organizaciones/mias` | `nombre`, `rol` |
| Auth | `POST /api/organizaciones/{orgId}/auditoria` | `accion`, `actorId`, `desdeUtc`, `hastaUtc` |
| Auth | `POST /api/roles` | `nombre` |
| Auth | `POST /api/auth/sessions` | `desdeUtc`, `hastaUtc` |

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

The future Angular client should use `@microsoft/signalr` with `accessTokenFactory`, `withAutomaticReconnect()`, and an initial POST-list/re-sync on reconnection, preserving pagination and filters. Browsers may send tokens in the `access_token` query parameter on `/hubs/tenant`: ensure reverse proxies never log that query string. Multiple replicas require a distributed SignalR scale-out solution and further load tests.

## Operational hardening

`/health` = liveness. `/health/ready` checks SQL and remote dependencies. HTTPS is mandatory outside Development. Set exact proxy IPs in `ReverseProxy:TrustedProxies`, and secure the HTTPS edge plus internal network. Do not accept forwarded headers from arbitrary clients.

EF migrations add indexes for tenant-scoped sorted reads. Benchmark with representative data before introducing further indexes. SQL integration tests require local SQL Server and are **not yet verified in this environment**. See `scripts/EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1` and `scripts/VALIDAR_MIGRACIONES_SQL_AISLADAS.ps1`.

### End-to-end tests to run locally
Cross-tenant isolation; two same-tenant subscribers; permission revocation while connected; no event on rollback; reconnect and resync; page-bound validation. Avoid exposing credentials in bug reports.
