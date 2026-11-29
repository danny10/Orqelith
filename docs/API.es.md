> **Actualización de seguridad vigente:** [Guía de seguridad y aceptación](SECURITY-HARDENING.es.md). Incluye rate limit general, CSP, recuperación de 30 min, confirmación de correo de 24 h, migración de secretos MFA, Gitleaks, CodeQL y evidencia CI. Las instrucciones anteriores que contradigan esta guía quedan sustituidas.

# Referencia de la API HTTP

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.


> **Cambio de contrato de listados:** los listados comerciales se consultan con `POST` y cuerpo JSON; en esos contratos no se envían filtros ni parámetros de paginación por URL. Los `GET` por identificador, las operaciones de escritura y SignalR siguen sin modificaciones. [Contratos de filtros y ordenamiento](PAGINACION_Y_REALTIME.es.md).
## Convenciones

Puertos del perfil local (`launchSettings.json`): Auth `http://localhost:5101`, Clientes `http://localhost:5102`, Cobros `http://localhost:5103`. Swagger en `/swagger` **solo en Development**. Cada API ofrece `GET /health` (liveness) y `GET /health/ready` (disponibilidad de dependencias).

Salvo indicación **Público**, enviar `Authorization: Bearer <ACCESS_TOKEN>`. Los roles actuales incluyen `AdministradorGlobal`, `AdministradorEmpresa`, `Operador` y `Consulta`, sujetos además a permisos específicos y contexto de organización válido. El registro público está cerrado (403). Las cuentas empresariales se crean o vinculan mediante una organización autorizada; Global puede crear cuentas personales independientes.

### Auth (`:5101`)
| Método | Ruta | Acceso | Uso |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | Público | Registro público cerrado; 403 |
| POST | `/api/auth/login` | Público | Login con email y contraseña |
| POST | `/api/auth/refresh` | Público | Rotación refresh token |
| GET | `/api/auth/session/validate` | Autenticado | Comprobación de sesión vigente (204 o 401) |
| POST | `/api/auth/sessions` | Autenticado | Listar sesiones del usuario |
| POST | `/api/auth/logout` | Autenticado | Revocar la sesión actual; 204 |
| POST | `/api/auth/logout-all` | Autenticado | Revocar todas las sesiones propias; 204 |
| DELETE | `/api/auth/sessions/{sid}` | Autenticado | Revocar una sesión propia; 204 |
| GET | `/api/usuarios/me` | Autenticado | Perfil del usuario actual |
| POST | `/api/roles` | Administrador | Listar roles |

### Clientes (`:5102`)
| Método | Ruta | Acceso | Uso |
| --- | --- | --- | --- |
| POST | `/api/personas` | Admin / Operador | Crear persona natural o jurídica; 201 |
| POST | `/api/personas/listar` | Autenticado | Listar con búsqueda/filtros y paginación en JSON (por ejemplo, `tipo: 1` o `tipo: 2`) |
| GET | `/api/personas/{id}` | Autenticado | Consultar persona |
| PUT | `/api/personas/{id}` | Admin / Operador | Actualizar persona |
| POST | `/api/empresas` | Admin / Operador | Crear persona jurídica y detalle empresarial; 201 |
| POST | `/api/empresas/listar` | Autenticado | Listar empresas |
| GET | `/api/empresas/{id}` | Autenticado | Consultar por `Persona.Id` |
| PUT | `/api/empresas/{id}` | Admin / Operador | Actualizar información; no cambia documento/NIT |

### Cobros (`:5103`)
| Método | Ruta | Acceso | Uso |
| --- | --- | --- | --- |
| POST | `/api/cobros` | Admin / Operador | Crear cobro con `Idempotency-Key` obligatorio; 201 |
| GET | `/api/cobros/{id}` | Autenticado | Consultar según tenant y permiso; Operador/Consulta limitado al propietario |
| POST | `/api/cobros/listar` | Autenticado | Listado paginado y filtrado; `personaId` opcional en JSON, siempre restringido a los permisos de la organización |
| PUT | `/api/cobros/{id}` | Admin / Operador | Editar descripción/vencimiento en estado pendiente |
| POST | `/api/cobros/{cobroId}/abonos` | Admin / Operador | Registrar abono parcial con clave de idempotencia |
| POST | `/api/cobros/{cobroId}/pagos` | Admin / Operador | Liquidar saldo con clave de idempotencia |
| GET | `/api/cobros/{cobroId}/saldo` | Autenticado | Total, pagado y pendiente |
| POST | `/api/cobros/{cobroId}/movimientos` | Autenticado | Historial filtrable y paginado en JSON (predeterminado 20; máximo 100) |

## Contratos y reglas

- **Concurrencia comercial (E1-P1):** los DTO de respuesta de Personas, Empresas y Cobros incluyen `rowVersion` (Base64 de 8 bytes). Los tres PUT exigen la versión leída; Empresa exige también `empresaRowVersion`, que puede ser `null` explícito solo si el detalle no existe. Omisión/formato inválido: 400; conflicto: 409 con ProblemDetails, sin reintento automático. El contrato de escritura es incompatible con clientes antiguos que no envían versiones. Ver [concurrencia comercial](CONCURRENCY-COMMERCIAL.es.md).

- `RegisterDto`: `nombreCompleto`, `email`, `password`. Identity exige mínimo 12 caracteres y mayúscula, minúscula, número y carácter especial.
- `CreatePersonaDto`: `tipoPersona` (1 natural; 2 jurídica), `tipoDocumento`, `numeroDocumento`, `email`; para natural `nombres` + `apellidos`; para jurídica `razonSocial`. Contacto adicional opcional.
- `CrearEmpresaDto`: `tipoDocumento` (predeterminado `NIT`), `numeroDocumento`, `razonSocial`, `email`; opcionales `nombreComercial`, `representanteLegal`, `actividadEconomicaCiiu`, `matriculaMercantil`, `digitoVerificacion`.
- `CreateCobroDto`: `personaId`, `tipoCobro` (1 individual; 2 empresarial), `descripcion`, `valorTotal`, `moneda` (solo `COP`) y `fechaVencimiento` (formato `YYYY-MM-DD`). Valor positivo con máximo dos decimales.
- `RegistrarPagoDto`: `monto`, `metodoPago`, `referencia` y `observacion` opcionales. El abono es **menor** que el saldo; un pago total coincide exactamente con el saldo.
- `Idempotency-Key`: UUID nuevo por operación distinta. Repetir la misma solicitud devuelve el resultado registrado; cambiar el contenido con la misma clave produce `409`. El servidor normaliza UUID válidos al formato `D` en minúsculas; rechaza valores vacíos, UUID cero, inválidos o de más de 128 caracteres (400). Reutiliza la misma clave para reintentar una operación incierta.
- Los enumerados se serializan como **números** con la configuración JSON actual y los nombres de propiedades usan camelCase.

### Ejemplos ilustrativos

```http
POST /api/cobros HTTP/1.1
Authorization: Bearer <ACCESS_TOKEN>
Idempotency-Key: 11111111-1111-4111-8111-111111111111
Content-Type: application/json

{"personaId":"22222222-2222-4222-8222-222222222222","tipoCobro":1,"descripcion":"Servicio de ejemplo","valorTotal":100000.00,"moneda":"COP","fechaVencimiento":"2026-12-31"}
```

```http
POST /api/cobros/<COBRO_UUID>/abonos HTTP/1.1
Authorization: Bearer <ACCESS_TOKEN>
Idempotency-Key: 33333333-3333-4333-8333-333333333333
Content-Type: application/json

{"monto":25000.00,"metodoPago":"TRANSFERENCIA","referencia":"EJEMPLO"}
```

## Respuestas y errores

Algunas respuestas exitosas de controladores usan `{ "success": true, "message": "...", "data": ... }`. Estados habituales: 200 consulta/actualización/pago; 201 creación; 400 validación/negocio; 401 autenticación; 403 rol insuficiente; 404 inexistente o cobro ajeno; 409 conflicto; 429 límite de solicitudes según política; 502 dependencia Clientes; 500 error inesperado. El framework puede devolver su propio formato para errores de modelo o autenticación.

Las excepciones de aplicación se representan como `application/problem+json` con `status`, `title`, `detail`, `instance`, `traceId`. Se adjunta `X-Trace-Id` en la cabecera de respuesta. Las excepciones internas no revelan la traza completa al cliente.

Ver [Seguridad](SECURITY.es.md) y [Modelo de datos](DATA-MODEL.es.md).


## Transporte seguro de sesión y validación
Consulta [seguridad y criterios de aceptación](HARDENING.es.md). El refresh JSON solo está disponible para clientes de desarrollo sin contexto de navegador; Angular usa cookie HttpOnly.

## Contratos incorporados en Fase 3

| Método | Ruta | Uso |
|---|---|---|
| GET | `/api/modulos/actual` | Catálogo y capacidades del contexto |
| PUT | `/api/modulos/{code}/admision` | Pausar/reanudar altas; administración autorizada |
| GET | `/api/modulos/admision/{code}` | Consulta de admisión con permiso de creación |
| GET, POST | `/api/estructura/unidades` | Listar y crear unidades |
| PUT | `/api/estructura/unidades/{id}` | Modificar unidad |
| GET | `/api/estructura/sucursales/{sucursalId}/asignaciones` | Listar asignaciones |
| PUT | `/api/estructura/sucursales/{sucursalId}/asignaciones/{usuarioId}` | Asignar/revocar según DTO |
| GET | `/api/estructura/sucursales/propias` | Sucursales propias |
| GET, POST, PUT | `/api/personal/espacio` | Espacio privado de la cuenta |
| GET, POST | `/api/personal/cuentas` | Listar y crear (Global autorizado) |
| PUT | `/api/personal/cuentas/{id}/estado` | Estado de cuenta personal |
| GET | `/api/flujos/reglas; /api/flujos/solicitudes; /api/flujos/responsables` | Listados según contexto/política |
| PUT | `/api/flujos/reglas` | Guardar regla, administración |
| POST | `/api/flujos/solicitudes` | Nueva solicitud o reemisión vinculada (`origenSolicitudId`, `origenVersion`) |
| PUT | `/api/flujos/solicitudes/{id}/decision` | Aprobar, rechazar, cancelar o reasignar según permiso |
| GET | `/api/cobros/{cobroId}/conciliacion` | Conciliación; admin y permisos CobrosRead/PagosRead |

Las nuevas listas administrativas pueden usar GET y query string (`pagina`, `tamanoPagina`, etc.). Los DTO y Swagger Development son autoridad para campos, validación y respuestas; no se promete un envelope único para todas las API. `404` puede representar recurso fuera de alcance; `429` se aplica según políticas de limitación.


## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](PROJECT-STRUCTURE.es.md) · [Postman](POSTMAN.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

Correo real pendiente; no exigir SMTP. Prevalece la guía de instalación y activación administrativa. PR #10 integrado; nueva revisión de Postman pendiente de ejecución.
