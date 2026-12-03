# Referencia de la API HTTP

Esta guía explica contratos, permisos y comportamiento; para el inventario exhaustivo de rutas, consulta [API-ROUTES](API-ROUTES.es.md).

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
| POST | `/api/roles` | `usuarios.manage`  | Listar roles |

### Clientes (`:5102`)

`clientes.read` y `clientes.write` requieren rol administrativo y contexto autorizado. Operador y Consulta reciben 403 aunque presenten un grant legado. La referencia reducida para cobros es `GET /api/personas/{id}/cobro` con `cobros.create`; no es lectura general de clientes.
| Método | Ruta | Acceso | Uso |
| --- | --- | --- | --- |
| POST | `/api/personas` | `clientes.write`  | Crear persona natural o jurídica; 201 |
| POST | `/api/personas/listar` | `clientes.read`  | Listar con búsqueda/filtros y paginación en JSON (por ejemplo, `tipo: 1` o `tipo: 2`) |
| POST | `/api/personas/buscar` | `clientes.read`  | Consultar persona |
| PATCH | `/api/personas/{id}` | `clientes.write`  | Actualizar persona |
| POST | `/api/empresas` | `clientes.write`  | Crear persona jurídica y detalle empresarial; 201 |
| POST | `/api/empresas/listar` | `clientes.read`  | Listar empresas |
| POST | `/api/empresas/buscar` | `clientes.read`  | Consultar por `Persona.Id` |
| PATCH | `/api/empresas/{id}` | `clientes.write`  | Actualizar información; no cambia documento/NIT |

### Cobros (`:5103`)
| Método | Ruta | Acceso | Uso |
| --- | --- | --- | --- |
| POST | `/api/cobros` | `cobros.create`  | Crear cobro con `Idempotency-Key` obligatorio; 201 |
| POST | `/api/cobros/buscar` | `cobros.read`  | Consultar según tenant y permiso; Operador/Consulta limitado al propietario |
| POST | `/api/cobros/listar` | `cobros.read`  | Listado paginado y filtrado; `personaId` opcional en JSON, siempre restringido a los permisos de la organización |
| PATCH | `/api/cobros/{id}` | `cobros.update`  | Editar descripción/vencimiento en estado pendiente |
| POST | `/api/cobros/{cobroId}/abonos` | `pagos.abono`  | Registrar abono parcial con clave de idempotencia |
| POST | `/api/cobros/{cobroId}/pagos` | `pagos.total`  | Liquidar saldo con clave de idempotencia |
| GET | `/api/cobros/{cobroId}/saldo` | `pagos.read`  | Total, pagado y pendiente |
| POST | `/api/cobros/{cobroId}/movimientos` | `pagos.read`  | Historial filtrable y paginado en JSON (predeterminado 20; máximo 100) |

## Contratos y reglas

- **Concurrencia comercial:** los DTO de respuesta de Personas, Empresas y Cobros incluyen `rowVersion` (Base64 de 8 bytes). Los tres PATCH exigen la versión leída; Empresa exige también `empresaRowVersion`, que puede ser `null` explícito solo si el detalle no existe. Omisión/formato inválido: 400; conflicto: 409 con ProblemDetails, sin reintento automático. El contrato de escritura es incompatible con clientes antiguos que no envían versiones. Ver concurrencia comercial.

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

Ver [Seguridad](SECURITY-HARDENING.es.md) y [Modelo de datos](DATA-MODEL.es.md).

## Transporte seguro de sesión y validación
Consulta [seguridad y criterios de aceptación](SECURITY-HARDENING.es.md). El refresh JSON solo está disponible para clientes de desarrollo sin contexto de navegador; Angular usa cookie HttpOnly.

## Contratos incorporados

| Método | Ruta | Uso |
|---|---|---|
| GET | `/api/modulos/actual` | Catálogo y capacidades del contexto |
| PATCH | `/api/modulos/{code}/admision` | Pausar/reanudar altas; administración autorizada |
| GET | `/api/modulos/admision/{code}` | Consulta de admisión con permiso de creación |
| POST | `/api/estructura/unidades/listar`, `/api/estructura/unidades` | Listar y crear unidades |
| PATCH | `/api/estructura/unidades/{id}` | Modificar unidad |
| POST | `/api/estructura/sucursales/{sucursalId}/asignaciones/listar` | Listar asignaciones |
| PATCH | `/api/estructura/sucursales/{sucursalId}/asignaciones/{usuarioId}` | Asignar/revocar según DTO |
| POST | `/api/estructura/sucursales/propias/listar` | Sucursales propias |
| GET, POST, PATCH | `/api/personal/espacio` | Espacio privado de la cuenta |
| POST | `/api/personal/cuentas/listar`, `/api/personal/cuentas` | Listar y crear (Global autorizado) |
| PATCH | `/api/personal/cuentas/{id}/estado` | Estado de cuenta personal |
| POST | `/api/flujos/reglas/listar`; `/api/flujos/solicitudes/listar`; `/api/flujos/responsables/listar` | Listados según contexto/política |
| POST, PATCH | `/api/flujos/reglas` | Crear (201, sin versión) o actualizar (200, con versión); administración |
| POST | `/api/flujos/solicitudes` | Nueva solicitud o reemisión vinculada (`origenSolicitudId`, `origenVersion`) |
| PUT | `/api/flujos/solicitudes/{id}/decision` | Aprobar, rechazar, cancelar o reasignar según permiso |
| GET | `/api/cobros/{cobroId}/conciliacion` | Conciliación; admin y permisos CobrosRead/PagosRead |

Los listados administrativos indicados usan POST y filtros JSON (`pagina`, `tamanoPagina`, etc.). Los DTO y Swagger Development son autoridad para campos, validación y respuestas; no se promete un envelope único para todas las API. `404` puede representar recurso fuera de alcance; `429` se aplica según políticas de limitación.

## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](ARCHITECTURE.es.md#estructura-del-repositorio) · [Postman](../postman/TESTING-GUIDE.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

## Administración de organizaciones

### Diseño y acceso

OrqelithAuth es propietario de Organizacion, Membresia, Usuario, RefreshToken y AuditoriaAuth. Las organizaciones no son las empresas cliente de OrqelithClientes. El global administra el listado completo (incluye inactivas); el contexto operativo se exige incluso al global en Clientes y Cobros. AdministradorEmpresa opera su ficha y sus usuarios no privilegiados; Operador y Consulta reciben una proyección limitada de su organización. El rol legado Administrador no otorga privilegios nuevos. La selección múltiple solo muestra membresías vigentes.

La interfaz conserva Emerald, avatar, Mi perfil, Mis sesiones, temas y MFA. Organizaciones en menú lateral para Global y roles sin contexto; los usuarios empresariales con contexto pueden consultar su empresa y cambiar de organización. Ingresar y salir de contexto rotan credenciales sin reiniciar la sesión. Los módulos comerciales futuros no se presentan como implementados.

### Contratos

Base `/api/organizaciones`; JSON camelCase. Listados POST con `pagina`, `tamanoPagina` (1–100), `ordenCampo`, `ordenDireccion` (`asc`/`desc`).

| Método / ruta | Contrato / autorización |
|---|---|
| POST /listar | Global MFA; busqueda, activa, pais, ciudad, moneda, tipoIdentificacion; resumen total/activas/inactivas |
| POST / | Global MFA; `{datos, administradores[], activa}`; 201; 1–50 administradores nuevos `{email,nombreCompleto,password,vincularExistente:false,enviarInvitacion}` |
| GET /{id} | Global o miembro en contexto propio; `{datos,puedeEditar,organizacionesDisponibles}`; datos fiscales y RowVersion solo administradores autorizados |
| GET /actual | Organización en el JWT |
| PATCH /{id} | `{datos,rowVersion}`; admin autorizado; 409 si versión obsoleta |
| PATCH /{id}/estado | Global; `{activa,motivo,rowVersion}`; 200 con sesionesRevocadas |
| POST /{id}/usuarios/listar | Admin autorizado; busqueda, rol, activa |
| POST /{id}/usuarios | `{usuario,rol,permisos}`; 201 |
| PATCH /{id}/usuarios/{usuarioId} | `{rol,permisos,activa,membresiaVersion}`; 204; no autoedición ni pérdida de último administrador |
| POST /{id}/usuarios/{usuarioId}/invitacion | Reenvío de cuenta activa sin correo confirmado |
| POST /auditoria/listar | Filtros organizacionId, actorId, accion, entidad, desdeUtc, hastaUtc; solo Global |
| POST /mias | Membresías activas del usuario |

`POST /api/auth/contexto/{id}` y `/api/auth/contexto/salir` (solo Global para salir) devuelven tokens nuevos; cuerpo `{}`. Registro público `/api/auth/register` devuelve 403. El bootstrap offline inicial sigue reservado para Global. Las cuentas empresariales sin membresía activa en una organización activa no pueden iniciar sesión; no se borran. Para obtener contexto empresarial, la cuenta debe estar activa y tener correo confirmado o activación administrativa (`AccesoHabilitado`), además de cumplir los requisitos de membresía y rol. Mientras el cambio obligatorio de contraseña esté pendiente, no se emiten roles ni contexto empresarial. Si falta tanto la confirmación de correo como la activación administrativa, no se emite contexto empresarial. Una sola membresía activa elegible habilita contexto automáticamente; varias requieren selección autorizada. Global y las cuentas personales tienen reglas de acceso propias.

Datos empresariales: nombre, razón social, nombre comercial, tipo/número identificación, correo, teléfono, sitio web HTTPS, país, departamento, ciudad, dirección, código postal, representante, URL HTTPS del logotipo, moneda, zona horaria, idioma. Campos nuevos opcionales para compatibilidad. La configuración fiscal avanzada y almacenamiento de archivos pertenecen a fases futuras. El administrador de empresa puede editar los campos corporativos, no cambiar el estado. Las cuentas existentes solo se vinculan con confirmación explícita y las condiciones vigentes del servicio; correo confirmado o acceso administrativo habilitado, no Global. Envío de correo tras commit: si falla, se conserva la cuenta y se ofrece reenvío; no se informa un éxito de envío falso. Correo deshabilitado por defecto. Usar activación administrativa (`enviarInvitacion=false`) y cambio obligatorio de contraseña inicial; no se necesita confirmar correo para esta modalidad. No se guarda secreto en auditoría.

### Seguridad y auditoría

MFA obligatorio para Global y al iniciar sesión si está habilitada para otros roles, cinco fallos de contraseña/código incorrecto, bloqueo 15 min; MFA solicitado sin código no consume intento. Access token 15 min, inactividad 30 min por actividad real, máximo absoluto 8 h. `ctx` distingue cada contexto y se conserva en refresh; cambiar o salir genera otro. Los tokens de versiones anteriores sin `ctx` requieren nuevo login tras migración. Validación remota de sesiones permanece obligatoria; SignalR revalida cada destinatario antes de emitir y monitorea conexiones. Una petición ya autorizada y en ejecución no equivale a una nueva petición después de la suspensión; probar condiciones de carrera reales antes de publicar.

Desactivar organización no cambia Usuario.Activo ni Membresia.Activa. Revoca sesiones de ese contexto y sesiones sin contexto de afectados sin otra empresa activa. Reactivar no revive tokens. Global mantiene la posibilidad de login global. Modificar membresías revoca sesiones del usuario (incluidas otras organizaciones por precaución); Global no puede otorgarse rol mediante estos endpoints. El último administrador de una organización activa se protege en los cambios de membresía. No hay endpoint de baja de administrador global; el bootstrap es operación offline controlada.

AuditoriaAuth se amplía con entidad, entidadId, valores anteriores/nuevos, campos modificados, motivo y transactionId. Escrituras de administración y sus eventos se guardan en transacción. RowVersion de organización se envía en Base64; conflicto 409. La auditoría no es un mecanismo inmutable frente a operadores de BD ni una certificación normativa. Para producción, permisos de BD, retención, monitorización y almacenamiento seguro de secretos son necesarios. No imprimir JWT ni secretos TOTP en logs. La IP no se registra en la ampliación: requeriría política de privacidad y proxy confiable.

## Contratos de búsqueda

Los listados enumerados abajo utilizan **POST con JSON** para filtros, página y orden. Las búsquedas exactas comerciales usan POST `/buscar` con `{"id":"UUID"}` y devuelven `data` como lista de un elemento, o 404 cuando no existe o está fuera del alcance. Las ediciones comerciales usan PATCH con versión. Consulta [rutas API](API-ROUTES.es.md).

| Servicio | Método y ruta | Filtros opcionales | Orden permitido |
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

Cuerpo básico válido para todos:

```json
{"pagina": 1, "tamanoPagina": 20, "ordenDireccion": "desc"}
```

`ordenCampo` es **opcional**. Utiliza uno de los campos admitidos en la tabla para el listado correspondiente. `ordenDireccion` es `asc` o `desc`. La página predeterminada es 1, el tamaño predeterminado 20 y el máximo 100. Los filtros son opcionales; las fechas usan ISO 8601 y `DateOnly` usa `YYYY-MM-DD`. Los enums aceptan su valor numérico predeterminado en JSON.

Ejemplo de Personas:

```http
POST /api/personas/listar
Content-Type: application/json
Authorization: Bearer <JWT>
```
```json
{
  "pagina": 1,
  "tamanoPagina": 20,
  "texto": "Ejemplo",
  "activo": true,
  "ordenCampo": "nombres",
  "ordenDireccion": "asc"
}
```

Ejemplo de Cobros:

```json
{
  "pagina": 1, "tamanoPagina": 20,
  "personaId": null,
  "estado": null,
  "valorMinimo": 10000,
  "valorMaximo": 500000,
  "ordenCampo": "fechaCreacionUtc",
  "ordenDireccion": "desc"
}
```

Los filtros son propiedades **planas**, no un objeto adicional `filtros`. El JSON jamás permite seleccionar libremente el tenant: el filtro de organización proviene de la identidad verificada, las membresías y los filtros EF. Se aplican los filtros **antes de Count, ordenamiento y Skip/Take**. No se concatena SQL de entrada libre.

Clientes y Cobros conservan el envoltorio `success/message/data` con `data:{pagina,tamanoPagina,totalRegistros,totalPaginas,registros}`. Los listados Auth entregan el objeto de paginación directamente, excepto `roles` y `sessions`, que conservan su envoltorio `ApiResponseDto`.

## Tiempo real

- Clientes: `/hubs/tenant` en el origen `http://localhost:5102` (producción HTTPS).
- Cobros: `/hubs/tenant` en el origen `http://localhost:5103`.
- Recepción: método cliente SignalR `entity.changed`, payload `{ "tipo": "persona.changed", "id": "...", "accion":"created", "fechaUtc":"..." }` (tipos: `persona`, `empresa`, `cobro`, `pago`).
- Para `pago.changed`, `id` indica el cobro cuya información de pagos/saldo cambió.
- Las operaciones POST/PATCH y pagos/abonos disparan invalidaciones después de regresar satisfactoriamente de la transacción SQL. No se envía PII ni el registro completo.
- No existe método `JoinTenant`: la organización se deriva exclusivamente del `org_id` del JWT validado. La conexión requiere sesión activa y `clientes.read` o `cobros.read`/`pagos.read` según el servicio.
- Antes de **cada** notificación, el servidor revalida la sesión y los permisos contra Auth; las conexiones revocadas son abortadas. También se cierra al vencer el JWT.
- El frontend debe ejecutar de nuevo el POST JSON del listado con los filtros y página actuales tras el evento, respetando filtros y orden. Los eventos son *best effort* y no sustituyen las lecturas REST; realizar una resincronización tras reconexión.
- Para las futuras interfaces comerciales Angular, el cliente de `@microsoft/signalr` deberá usar `accessTokenFactory`, `.withAutomaticReconnect()` y reconexión al cambiar de organización/token.
- Al usar WebSockets en navegador se transporta `access_token` por query string exclusivamente en `/hubs/tenant`. **No registrar URL completa con query string ni el token** en reverse proxy u observabilidad.
- Cada instancia mantiene sus conexiones en memoria. Para escalar a varias réplicas se requerirá Azure SignalR Service o un backplane, validación de revocación entre instancias y prueba de carga.

## Concurrencia optimista comercial

- Persona, Empresa y Cobro tienen `ROW_VERSION rowversion NOT NULL`, generado por SQL Server. No representa una fecha, orden de negocio ni permiso; se trata como token opaco. Los DTO de lectura/creación devuelven el valor en Base64 (ocho bytes decodificados). Los listados también devuelven versiones. Los PATCH de personas y cobros requieren `rowVersion`; el PATCH de empresas requiere además `empresaRowVersion`. Este último campo debe estar presente, aunque sea `null` si la fila complementaria no existía al consultar. Las creaciones no exigen versiones.
- Tras cargar el recurso con los filtros de organización, propietario y permisos ya existentes, el servicio compara la versión enviada con la leída. En Clientes, las entidades rastreadas conservan el valor original de concurrencia y EF lo incluye en UPDATE. `DbUpdateConcurrencyException` se convierte en 409. Empresa guarda Persona, Empresa y auditorías con un solo SaveChanges; los conflictos de inserción del detalle heredado también son 409. No se guarda parcialmente ninguna de las dos filas.
- En Cobros, `ExecuteUpdateAsync` conserva los predicados de organización, propietario y estado Pendiente, añade la igualdad de la versión y comprueba filas afectadas. La auditoría y la lectura de la versión resultante se realizan en la transacción antes de confirmar. Los pagos siguen usando saldo condicionado, idempotencia y Outbox; no se modifican sus escrituras ni se propaga cancelación a ellas. SQL Server cambia la versión del cobro cuando un pago cambia la fila.
- Petición inválida: 400. Recurso no autorizado con petición válida: 404 (o 401/403 según la política). Conflicto: 409 ProblemDetails. Las notificaciones existentes se emiten únicamente después de una acción exitosa. No retornar el estado de recursos no autorizados ni reintentar automáticamente con una versión nueva.
- El cambio exige coordinar consumidores de los tres PATCH. Las interfaces comerciales Angular aún están planificadas; el futuro formulario conservará el token de la consulta original y el borrador si recibe 409. No mostrará versiones ni identificadores técnicos. Cobros sigue consumiendo el DTO reducido de lectura de Clientes. El inventario vigente registra los contratos POST/PATCH.

### Identidad de documento

Para CC, CE, PPT, DNI, CURP y NIT, los espacios ASCII, puntos y guiones no distinguen números; se comparan letras ASCII en mayúsculas y todos los dígitos, incluidos ceros iniciales. El número de presentación no se reescribe y el dígito de verificación NIT sigue siendo independiente. PP, OTRO y tipos no reconocidos conservan la semántica anterior. Un formato inválido devuelve 400 y una clave duplicada dentro de la organización devuelve 409. No cambia el permiso de acceso ni la ruta.

## Concurrencia administrativa

- `Membresia.RowVersion`: SQL Server rowversion, 8 bytes, Base64 en JSON. GET/listados autorizados devuelven `membresiaVersion`. Edición directa, edición de acceso y selección por lote requieren el token original. Las selecciones duplicadas se detectan por organización y usuario, no por token. El servidor verifica autorización antes del conflicto de recurso.
- Estado de cuentas: `versiones` es un objeto de usuario GUID a `ConcurrencyStamp`, con una entrada por usuario. La edición individual de datos mantiene su versión existente. Token ausente/inválido: 400; obsoleto: 409. La aplicación conserva las transacciones y comprobaciones de último administrador, acceso, revocación y auditoría. No reintentar automáticamente escrituras con una nueva versión.
- Migración ampliativa de Auth `20261128020000_ConcurrenciaMembresias` (conjunto actual: Auth 20, Clientes 8, Cobros 10). Validar `has-pending-model-changes` y SQL aislado. Aplicar migraciones sobre bases existentes únicamente con autorización y respaldo verificado. Para revertir, usar backend compatible y respaldo; Down elimina solo columna de versión.
- Pruebas: dos contextos SQL, ABA (mismos valores con token distinto), edición directa y acceso, lote obsoleto y duplicados, cambio de cuenta obsoleto, regresiones de revocación, permisos y atomicidad; Vitest comprueba cuerpos HTTP.
- Angular conserva los borradores no secretos rechazados y las selecciones de lote para revisión; no reenvía automáticamente escrituras obsoletas.
