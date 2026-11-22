# Referencia funcional de las APIs

[English](API.md)

Los contratos, DTO y ejemplos ejecutables se mantienen en Swagger cuando cada servicio está iniciado y en [la colección Postman de 84 peticiones](../postman/Orqelith.postman_collection.json). Este documento es una guía de navegación, **no** sustituye OpenAPI.

| Servicio | Puerto local | Rutas representativas |
| --- | --- | --- |
| Auth | `5101` | `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/contexto/{organizacionId}`, `POST /api/auth/sessions`, `DELETE /api/auth/sessions/{sesionId}`, `POST /api/organizaciones/listar` |
| Clientes | `5102` | `POST /api/personas`, `GET/PUT /api/personas/{id}`, `POST /api/personas/listar`, `POST /api/empresas/listar` |
| Cobros | `5103` | `POST /api/cobros`, `GET/PUT /api/cobros/{id}`, `POST /api/cobros/listar`, `POST /api/cobros/{id}/abonos`, `POST /api/cobros/{id}/pagos`, `GET /api/cobros/{id}/saldo`, `POST /api/cobros/{id}/movimientos` |
| Clientes/Cobros | `5102/5103` | SignalR `/hubs/tenant`: evento `entity.changed`, método de Hub `GetMySessionId()` |
| Los tres | según API | `GET /health`, `GET /health/ready` |

**Autorización:** endpoints protegidos requieren JWT vigente; operación organizacional requiere contexto de organización y permiso. No se debe usar el token sin contexto para modificar cobros. Los endpoints de listados admiten JSON y paginación. `GetMySessionId()` **no** se invoca por GET/POST HTTP; requiere una conexión SignalR autenticada.
