# Listados POST con JSON, paginación y SignalR (Backend)

## Contratos de búsqueda

Todos los listados ahora usan **POST** y reciben filtros, página y orden en el **JSON del cuerpo**. No hay endpoints de listado GET adicionales. Las operaciones GET por ID, saldo y health siguen intactas. Los POST de creación también siguen intactos.

| Servicio | Método y ruta | Filtros opcionales | Orden permitido |
|---|---|---|---|
| Clientes | `POST /api/personas/listar` | `texto`, `tipo`, `tipoDocumento`, `numeroDocumento`, `email`, `activo` | `fechaCreacionUtc`, `nombres`, `numeroDocumento`, `email`, `activo` |
| Clientes | `POST /api/empresas/listar` | `texto`, `tipoDocumento`, `numeroDocumento`, `email`, `activo` | `fechaCreacionUtc`, `razonSocial`, `numeroDocumento`, `email`, `activo` |
| Cobros | `POST /api/cobros/listar` | `personaId`, `texto`, `estado`, `tipoCobro`, `valorMinimo`, `valorMaximo`, `vencimientoDesde`, `vencimientoHasta` | `fechaCreacionUtc`, `fechaVencimiento`, `valorTotal`, `saldoPendiente`, `estado`, `nombreCliente` |
| Cobros | `POST /api/cobros/{cobroId}/movimientos` | `tipoMovimiento`, `metodoPago`, `montoMinimo`, `montoMaximo`, `desdeUtc`, `hastaUtc` | `fechaCreacionUtc`, `monto`, `metodoPago` |
| Auth | `POST /api/organizaciones/listar` | `nombre`, `activa` | `nombre`, `creadaUtc`, `activa` |
| Auth | `POST /api/organizaciones/mias` | `nombre`, `rol` | `nombre`, `rol` |
| Auth | `POST /api/organizaciones/{orgId}/auditoria` | `accion`, `actorId`, `desdeUtc`, `hastaUtc` | `creadaUtc`, `accion` |
| Auth | `POST /api/roles` | `nombre` | `nombre` |
| Auth | `POST /api/auth/sessions` | `desdeUtc`, `hastaUtc` | `fechaCreacionUtc`, `expiraUtc` |

Cuerpo básico válido para todos:

```json
{"pagina": 1, "tamanoPagina": 20, "ordenCampo": "fechaCreacionUtc", "ordenDireccion": "desc"}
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
- Las operaciones POST/PUT y pagos/abonos disparan invalidaciones después de regresar satisfactoriamente de la transacción SQL. No se envía PII ni el registro completo.
- No existe método `JoinTenant`: la organización se deriva exclusivamente del `org_id` del JWT validado. La conexión requiere sesión activa y `clientes.read` o `cobros.read`/`pagos.read` según el servicio.
- Antes de **cada** notificación, el servidor revalida la sesión y los permisos contra Auth; las conexiones revocadas son abortadas. También se cierra al vencer el JWT.
- El frontend debe ejecutar de nuevo el POST JSON del listado con los filtros y página actuales tras el evento, respetando filtros y orden. Los eventos son *best effort* y no sustituyen las lecturas REST; realizar una resincronización tras reconexión.
- En Angular, el cliente de `@microsoft/signalr` deberá usar `accessTokenFactory`, `.withAutomaticReconnect()` y reconexión al cambiar de organización/token.
- Al usar WebSockets en navegador se transporta `access_token` por query string exclusivamente en `/hubs/tenant`. **No registrar URL completa con query string ni el token** en reverse proxy u observabilidad.
- Cada instancia mantiene sus conexiones en memoria. Para escalar a varias réplicas se requerirá Azure SignalR Service o un backplane, validación de revocación entre instancias y prueba de carga.

## Salud y seguridad

- `/health`: liveness ligero.
- `/health/ready`: SQL y dependencias remotas (Auth / Clientes donde aplique).
- Fuera de Development solo se acepta HTTPS. Si hay proxy TLS, configurar `ReverseProxy:TrustedProxies` con la IP real del proxy (no `*`, ni aceptar cualquier origen) y reenviar `X-Forwarded-Proto`/`X-Forwarded-For`. Asegurar HTTPS al borde y limitar acceso interno a Kestrel.
- El SMTP real utiliza STARTTLS; Mailpit sigue limitado a Development.

## Migraciones y verificación

Nuevos índices de consulta: `IX_Persona_ORG_FECHA_ID`, `IX_Cobro_ORG_PERSONA_FECHA_ID`, `IX_AuditoriaAuth_ORG_FECHA_ID`, `IX_Organizacion_NOMBRE_ID` e índices de auditoría por organización/fecha. **Aplicar las nuevas migraciones EF en local explícitamente** y medir rendimiento con volúmenes realistas.

No se ejecutaron tests SQL desde este entorno. Ejecutar scripts `EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1` y `VALIDAR_MIGRACIONES_SQL_AISLADAS.ps1` contra `localhost`. Estas pruebas crean bases aisladas; nunca apuntar a bases de datos ajenas.

### Pruebas pendientes de extremo a extremo
1. Dos usuarios de la misma organización: A crea/edita; B recibe evento y actualiza el listado con POST JSON.
2. Usuario de otra organización no recibe el evento.
3. Revocación de membresía durante la conexión: ninguna notificación posterior llega al usuario.
4. Fallo de transacción: no sale aviso de cambio.
5. Corte y reconexión: cliente recupera la lista con POST JSON.
6. Página 2/última, límites 0/101 y listado vacío.
