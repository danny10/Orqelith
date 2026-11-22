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
