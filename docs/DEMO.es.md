# Demo de Tramavirel para revisor de GitHub / Alignerr

[English](DEMO.md)

**Duración adaptable:** se recomienda demostrar conceptos y resultados, no leer línea por línea los 84 métodos.

1. **Problema:** independientes y empresas necesitan clientes, cobros, abonos, saldos y cuentas protegidas por organización.
2. **Diseño:** presenta tres servicios + `Common`, bases de datos independientes, contratos HTTP y los costes frente al monolito.
3. **Inicio:** `README` → Swagger 5101/5102/5103 → health. Configuración local en claves privadas, sin credenciales compartidas.
4. **Identidad:** Global, MFA, organizaciones, contexto A y roles/operador. Explica JWT con `sid`/`org_id` y comprobación de sesión.
5. **Clientes:** crea persona/empresa y muestra `POST /listar` paginado; acceso a ID ajeno debe devolver `404`.
6. **Cobros:** crea 500.000 COP, abona 200.000, comprueba saldo 300.000, paga restante; exhibe reintento idempotente y rechazo de sobrepago.
7. **SignalR:** abre `tools/Orqelith_SignalR_Prueba_Visual.html`, conecta Admin A / Operador A / B, crea cobro y demuestra evento solo en A. Obtén `GetMySessionId()`, revoca y muestra desconexión; actualiza y comprueba solo Admin A.
8. **Discute tradeoffs:** mejorables: CORS, rate limits, secrets en producción, NuGet, outbox, correo y Angular posterior.

**Evita prometer:** escalabilidad demostrada por cargas reales, certificación de seguridad, entrega de correos, frontend Angular implementado o aprobación garantizada de Alignerr. Presenta resultados ejecutados y el trabajo pendiente por separado.
