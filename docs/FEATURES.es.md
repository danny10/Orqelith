# Funcionalidades actuales y límites

[English](FEATURES.md)

| Área | Implementado en el código | No confundir con |
| --- | --- | --- |
| Identidad | Registro, login, Identity, JWT, refresh con rotación, logout, sesiones, MFA TOTP | SSO empresarial o proveedor externo de identidad |
| Seguridad | Roles Global/Empresa/Operador, permisos, contexto org, validación remota, auditoría | Certificación de seguridad productiva |
| Organización | Organización, membresías, cambio de contexto | Una interfaz web multiempresa |
| Clientes | Personas y empresas cliente; creación, edición, consulta y listados POST JSON | ERP/CRM completo |
| Cobros | Cobros individuales/empresariales, saldo, pagos, abonos, movimientos, idempotencia | Pasarela de pagos o banca |
| Realtime | `entity.changed` en Clientes y Cobros, `GetMySessionId()`, monitor de revocación | Mensajería garantizada o historial de eventos |
| Operación | EF Core migrations, SQL health/readiness, Swagger, logging y tests | Despliegue productivo certificado |
| Correo | Flujos de tokens de confirmación/recuperación y servicio SMTP/Mailpit configurables | Entrega de mensajes extremo a extremo validada |

Los endpoints REST son la fuente de verdad. Un evento SignalR significa **“consulta de nuevo este registro”**. Los listados modernos usan **POST con JSON** para filtros/orden/paginación; `GET` permanece en consultas puntuales por ID.

Verificaciones anteriores en la copia limpia: **81/81 no SQL + 8/8 SQL aisladas = 89/89 locales**, más escenarios manuales de aislamiento y SignalR. GitHub Actions `Backend CI` también finalizó exitosamente después del commit `579975d`; CI no ejecuta las pruebas SQL. No se atribuyen nuevas ejecuciones a esta auditoría documental.
