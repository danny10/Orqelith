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

## Contratos compartidos para el frontend Angular

La respuesta de éxito común (`OrqelithCommon/Dto/ApiResponseDto.cs`) utiliza propiedades C# `Success`, `Message` y `Data`; comprueba la forma JSON serializada en Swagger/Postman antes de fijar tipos TypeScript. Los listados devuelven `ApiResponseDto<PagedResponseDto<T>>`; su estructura de paginación C# es `Pagina`, `TamanoPagina`, `TotalRegistros`, `TotalPaginas` y `Registros` (`PagedResponseDto.cs`). **No asumir que todas las operaciones devuelven JSON:** por ejemplo, las revocaciones de sesión responden `204 No Content`.

La solicitud base `ListRequestDto` tiene `Pagina` (por defecto **1**), `TamanoPagina` (por defecto **20**, máximo **100**), `OrdenCampo` y `OrdenDireccion` (`asc` / `desc`; por defecto `desc`). Cada listado añade sus propios filtros/campos permitidos; consulta su DTO y Swagger, no inventes nombres de filtros. El filtrado del contexto de organización se ejecuta en servidor antes de contar/paginar; **no enviar un identificador arbitrario de tenant como filtro de confianza**.

**Errores HTTP:** distinguir `400` (validación), `401` (sin autenticación/sesión inválida o bloqueo de login según flujo), `403` (permiso insuficiente), `404` (recurso inexistente o fuera del alcance permitido), `409` (conflictos según endpoint) y `429` (rate limiting de rutas Auth protegidas). No interpretar automáticamente un `404` como prueba de inexistencia global. El contrato exacto de errores debe comprobarse en el middleware `OrqelithCommon` y en respuestas de Swagger antes de codificar un interceptor genérico.

**SignalR:** conectarse mediante el cliente SignalR al Hub `/hubs/tenant` del servicio apropiado; suscribirse al nombre de evento de transporte **`entity.changed`**. El objeto contiene `Tipo` (ej. `cobro.changed`), `Id`, `Accion` y `FechaUtc` según `TenantChangeMessage`, con serialización JSON a verificar. Al recibirlo, reconsultar REST. `GetMySessionId()` se invoca en la conexión, no es endpoint HTTP.

**Fuente de verdad:** controladores y DTOs compilados + Swagger del servicio concreto. Esta página no declara rutas nuevas ni contratos pendientes como si ya existieran.
