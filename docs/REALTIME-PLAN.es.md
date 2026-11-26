# Roadmap: listas en tiempo real (Angular + SignalR)

[English](REALTIME-PLAN.md)

**No implementado en el backend ni frontend actual.** Un WebSocket no es una capacidad exclusiva del frontend: la API debe publicar los eventos después de confirmar los cambios en SQL Server. En .NET se propone ASP.NET Core SignalR, que puede utilizar WebSockets y otros transportes.

Flujo: `POST/PUT` autenticado → autorización + filtro de organización → transacción SQL confirmada → evento mínimo `persona.changed`/`cobro.changed` → hub SignalR → grupo `organization:{id}` → Angular actualiza lista o vuelve a solicitar la página afectada.

Reglas de seguridad:
- JWT y validación de sesión al establecer conexión; autorización por organización contra Auth, sin confiar en IDs recibidos desde Angular.
- No colocar información privada del registro en eventos; enviar preferentemente tipo, ID y versión, y recuperar por API autorizada.
- Revisar conexión/reconexión, revocación de permisos/sesiones, expiración del token, idempotencia y reconexión luego de interrupciones.
- Transmitir **después de COMMIT**. Para entrega confiable entre microservicios considerar patrón outbox y consumidor asíncrono.
- Los listados iniciales y las operaciones siguen siendo HTTP, con paginación; SignalR notifica invalidaciones para evitar recargar la página completa.

Primero se concluye auditoría y publicación de backend. Angular y SignalR permanecen en el roadmap posterior.
