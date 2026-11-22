# API overview

[Español](API.es.md)

Use runtime Swagger and the [84-request Postman collection](../postman/Orqelith.postman_collection.json) as the executable source of DTOs and examples. This is a route map, not a replacement for OpenAPI.

| Service | Local port | Representative routes |
| --- | --- | --- |
| Auth | `5101` | `POST /api/auth/login`, `/api/auth/refresh`, `/api/auth/contexto/{organizacionId}`, `/api/auth/sessions`; `DELETE /api/auth/sessions/{sesionId}`; `POST /api/organizaciones/listar` |
| Customers | `5102` | `POST /api/personas`, `GET/PUT /api/personas/{id}`, `POST /api/personas/listar`, `POST /api/empresas/listar` |
| Charges | `5103` | `POST /api/cobros`, `GET/PUT /api/cobros/{id}`, `POST /api/cobros/listar`, `POST /api/cobros/{id}/abonos`, `POST /api/cobros/{id}/pagos`, `GET /api/cobros/{id}/saldo`, `POST /api/cobros/{id}/movimientos` |
| Customers/Charges | `5102/5103` | SignalR `/hubs/tenant`, `entity.changed`, hub method `GetMySessionId()` |
| All | respective port | `GET /health`, `/health/ready` |

Protected calls require a current JWT, tenant-specific operations require selected organization and relevant permission. Advanced listings use **POST+JSON**. `GetMySessionId()` is a **hub invocation**, not HTTP GET/POST.

## Shared contracts for the future Angular frontend

Success envelopes use `ApiResponseDto<T>` (`Success`, `Message`, `Data` in C#); verify actual JSON casing in Swagger/Postman before locking TypeScript interfaces. POST listings return `ApiResponseDto<PagedResponseDto<T>>` with C# pagination fields `Pagina`, `TamanoPagina`, `TotalRegistros`, `TotalPaginas`, `Registros`. **Not all endpoints return JSON**: session revocation, for example, returns `204 No Content`.

Base `ListRequestDto` defines `Pagina` (default **1**), `TamanoPagina` (default **20**, max **100**), `OrdenCampo`, and `OrdenDireccion` (`asc` / `desc`, default `desc`). Domain-specific request DTOs define their own filters and allowed sort fields; do not infer them. Server tenant scoping runs before count/pagination; do not trust a freely supplied tenant ID as a search filter.

**HTTP handling:** distinguish `400` validation, `401` authentication/invalid session or account-lockout flow, `403` permission denial, `404` missing or out-of-scope resources, `409` endpoint-dependent conflicts, and `429` on rate-limited Auth actions. Confirm the error envelope with the `OrqelithCommon` exception middleware and runtime Swagger before implementing a global interceptor.

**SignalR:** connect with the SignalR client to the relevant service's `/hubs/tenant`; listen to transport event **`entity.changed`**. The `TenantChangeMessage` payload contains C# fields `Tipo` (e.g. `cobro.changed`), `Id`, `Accion`, `FechaUtc`; verify serialized JSON casing. Refresh through authenticated REST upon notification. `GetMySessionId()` is a Hub call, never an HTTP route.

**Authority:** source controllers/DTOs and each service's runtime Swagger. This guide does not invent new endpoints or claim planned contracts are implemented.
