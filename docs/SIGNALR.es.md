# SignalR — WebSockets, eventos y revocación de sesiones

[English](SIGNALR.md) · [HTML](../tools/Orqelith_SignalR_Prueba_Visual.html)

## ¿Para qué sirve?

El Hub `GET/WS /hubs/tenant` de **Clientes** (`localhost:5102`) y **Cobros** (`localhost:5103`) notifica cambios a consumidores autorizados de **una misma organización**. REST sigue siendo fuente de verdad; SignalR solo avisa `entity.changed` con datos reducidos (tipo, id, acción, UTC). No se envía un DTO financiero completo.

**Autorización:** JWT con contexto de organización, claims/permisos necesarios y validación de sesión en Auth. Los eventos solo se ofrecen a conexiones registradas con esa organización; cada destinatario se revalida antes de entregar. El monitor revisa conexiones periódicamente (intervalo actual de referencia de 10 segundos) y aborta las revocadas, sin aguardar otro cobro.

## Cómo usar el HTML suministrado

1. Inicia **Auth**, **Clientes** y **Cobros**; abre `tools/Orqelith_SignalR_Prueba_Visual.html` **localmente** (doble clic en Windows).
2. Selecciona **Cobros · localhost:5103** para `cobro.changed` o **Clientes · localhost:5102** para cambios de personas/empresas. Cambiar servicio cierra conexiones anteriores.
3. En la columna Administrador A pega el **valor real** de `{{adminEmpresaToken}}` generado por `06 → 09`; pulsa **Conectar**.
4. En Operador A pega el valor de `{{operadorToken}}` generado por `06 → 11`; conecta.
5. En Organización B pega `{{orgBToken}}` de `08 → 02`; conecta. Los tres deben indicar **«Handshake SignalR confirmado»**.
6. En Postman usa `05 → 16 · Crear cobro empresarial pendiente` con JWT del Admin A; comprueba `EVENTO` en A/Operador, ninguno en B.
7. En Operador pulsa **Consultar sesión**. El HTML invoca un método del Hub, `GetMySessionId()` — **no es una URL GET ni POST** — y muestra solo el `sid` de esa conexión.
8. En Postman, `09 → 07 · Revocar una sesión propia`: autenticación `{{operadorToken}}`, `sesionId` del paso 7. Se espera `204 No Content`.
9. Sin reconectar Operador, observa el cierre automático de su WebSocket. `05 → 17 · Actualizar cobro empresarial` con Admin A debe emitir `updated` para A, no para Operador revocado ni B.

## Diagnóstico

| Señal | Interpretación |
| --- | --- |
| «Handshake confirmado» | Hub autentica y acepta la conexión |
| «Consultar sesión» devuelve GUID | `GetMySessionId()` respondió usando esa conexión |
| `204` al revocar | Auth aceptó la operación; identifica siempre el `sid` correcto |
| «SignalR cerró la conexión» / código 1000 | WebSocket se cerró de modo normal tras la revocación detectada |
| Evento en B para acción de A | Problema de aislamiento: investigar, no publicar como aprobado |
| Evento en Operador tras revocar **el mismo sid** | Incidencia de seguridad: investigar trazas/validación antes de publicar |

**Seguridad del HTML:** es una herramienta de desarrollo, no un frontend de producción; envía JWT en la conexión `ws://127.0.0.1/...access_token=...`, lo que exige precaución con logs y capturas. El campo de token se limpia al iniciar conexión, no hay cookies ni almacenamiento local. No alojar públicamente ni pegar secretos en capturas. Cerrar HTML desconecta las sesiones WebSocket (no necesariamente revoca sus tokens).

## Limitaciones

Los avisos son **best effort**, no eventos garantizados. La revocación concurrente con un envío no ofrece orden total/atomicidad distribuida; la prueba documentada verifica la conducta **después** de que la API confirmó la revocación. Para Angular habrá reconexión controlada y reconsulta REST al reconectar.
