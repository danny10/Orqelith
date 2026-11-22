# Arquitectura, patrones y decisiones

[English](ARCHITECTURE.md)

## Alcance y organización

La solución `Orqelith.sln` agrupa **tres APIs separadas y una librería compartida**. Cada API define controladores, servicios, repositorios, entidades, DTO y DbContext, agrupados por módulo de dominio (`Modules/`). No existe una única base compartida entre servicios.

```text
Orqelith/
├── OrqelithAuth/       # Identity, JWT/MFA, sesiones, roles, organizaciones, auditoría
├── OrqelithClientes/   # Personas y empresas cliente
├── OrqelithCobros/     # Cobros, pagos, abonos, saldo e integraciones
├── OrqelithCommon/     # Contratos, seguridad, middlewares y realtime
├── tests/              # Auth / Clientes / Cobros
├── postman/            # 84 requests + 17 casos de seguridad + entorno ejemplo
├── tools/              # HTML local del Hub de SignalR
├── scripts/            # Setup, bootstrap, inicio y verificaciones
├── docs/               # Documentación ES/EN
└── Orqelith.sln
```

## Patrones presentes en el código

- **Separación por dominios (bounded-context orientado):** Auth gestiona identidades y membresías; Clientes datos de clientes; Cobros operaciones financieras.
- **Controller → Service → Repository:** HTTP y políticas, lógica de aplicación, acceso EF Core a SQL respectivamente. DTOs separan el contrato público de entidades persistidas.
- **DI y contratos (`I...Service` / `I...Repository`):** reduce acoplamiento en los módulos.
- **Base por servicio:** `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb`; las migraciones se gestionan por proyecto.
- **HTTP entre servicios:** Cobros consulta Clientes mediante cliente HTTP. Auth sirve validación remota de sesión para las APIs de negocio.
- **Transacciones, actualización condicional e idempotencia:** controlan reintentos y consistencia de movimientos económicos.
- **Aislamiento multiempresa:** el contexto `org_id` sale del JWT validado, no de un ID de organización enviado libremente por el consumidor; filtros y permisos limitan la visibilidad.
- **SignalR por organización:** Hub `/hubs/tenant`, eventos pequeños tras operaciones, registro de conexiones, autorización por sesión y monitor de revocación.
- **Observabilidad:** Serilog, errores centralizados y endpoints de salud.

## ¿Por qué microservicios en vez de monolito?

**Objetivo del proyecto:** demostrar límites claros, responsabilidad de datos, mecanismos de comunicación segura y evolución independiente por dominio. No se eligieron microservicios porque la escala actual los exija. Permiten practicar gobernanza de contratos, autorización entre APIs y separación de persistencia.

**Coste real de esta decisión:** tres procesos y bases que desplegar, latencia de HTTP, fallos parciales, consistencia entre servicios, más configuración, logging y pruebas. Para una empresa pequeña con un solo equipo, **un monolito modular puede ser más económico y simple**. El enfoque actual es una decisión de aprendizaje y portafolio, no una regla universal.

## Flujos representativos

**Cobro:** HTTP autenticado → JWT + sesión válida → contexto org/permiso → comprobar cliente mediante integración → servicio Cobros → persistir con transacción/idempotencia → `cobro.changed` (invalidación, no datos sensibles) → HTML/Angular refresca datos mediante REST autorizado.

**Revocación SignalR:** conexión WebSocket con JWT → Hub registra la sesión del usuario/organización → `GetMySessionId()` devuelve solo la sesión de la propia conexión → Auth revoca esa sesión → validador/monitor la detecta y cierra el WebSocket; publicar un evento también revalida al destinatario.

## Límites conocidos

No se ha implementado un bus de eventos ni patrón outbox. SignalR es una notificación **best effort**, no una garantía de entrega de mensajes de negocio; ante desconexión el cliente debe consultar REST. Tampoco hay afirmación de despliegue productivo, escalado horizontal ni observabilidad distribuida certificada.
