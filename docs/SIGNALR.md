# SignalR — WebSockets, events and revoked sessions

[Español](SIGNALR.es.md) · [Local HTML client](../tools/Orqelith_SignalR_Prueba_Visual.html)

The Hub `/hubs/tenant` runs in **Customers** (`localhost:5102`) and **Charges** (`localhost:5103`). It pushes small `entity.changed` invalidation messages (resource type, ID, action and UTC timestamp) to authenticated connections in the **same tenant**; REST is the authoritative source.

## Manual demo

1. Start Auth, Customers and Charges. Open `tools/Orqelith_SignalR_Prueba_Visual.html` locally; choose **Cobros · localhost:5103** for charges or **Clientes · localhost:5102** for customer events.
2. Paste the **real JWT value** from Postman `{{adminEmpresaToken}}` into Company Admin A (request `06 → 09`), `{{operadorToken}}` into Operator A (`06 → 11`), `{{orgBToken}}` into Other organization B (`08 → 02`), then click **Conectar** in each column.
3. Wait for all three **Handshake SignalR confirmado** states. Execute Postman `05 → 16` with Company Admin A: both A connections receive the creation event, B receives none.
4. Click **Consultar sesión** in Operator panel. This invokes **`GetMySessionId()` through SignalR** (not a REST GET/POST endpoint), displaying the exact session GUID for that WebSocket.
5. In Postman, execute `09 → 07 · Revocar una sesión propia`, authenticated with the Operator's token and the GUID from step 4; expect `204`. Do not reconnect Operator.
6. Verify its socket closes automatically; then call `05 → 17` with Company Admin A. Admin receives `updated`, revoked Operator and B do not.

## Security and limitations

JWT, organization context, permissions and remote Auth session validity are checked. A background monitor (currently every 10 seconds) closes invalid sessions even when no changes occur, and publishing checks each recipient before delivery. The HTML is **local-only** and uses a JWT in the WebSocket query (development only; avoid logging/sharing token URLs). Connection state is not persisted in browser storage.

Notifications are **best effort**; reconnecting clients must refresh data from authorized REST APIs. Atomic ordering with a concurrent revocation transaction is not guaranteed. An event delivered to B or to the same revoked `sid` after confirmed revocation is a security issue requiring investigation.
