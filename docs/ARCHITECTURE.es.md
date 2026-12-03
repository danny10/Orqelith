# Arquitectura

## Estilo y propiedad de los datos

TRAMAVIREL utiliza .NET 10 con tres APIs ASP.NET Core y una biblioteca compartida. Cada API tiene su `DbContext` y su base SQL Server; `OrqelithCommon` comparte contratos y componentes transversales, **no** una base de datos.

```mermaid
flowchart LR
    Cliente[Angular Admin / consumidor API] --> Auth[OrqelithAuth]
    Cliente --> Personas[OrqelithClientes]
    Cliente --> Cobros[OrqelithCobros]
    Cobros -->|HTTP GET persona con token Bearer| Personas
    Auth --> A[(TramavirelAuthDb)]
    Personas --> B[(TramavirelClientesDb)]
    Cobros --> C[(TramavirelCobrosDb)]
    Comun[OrqelithCommon] -. librería .-> Auth
    Comun -. librería .-> Personas
    Comun -. librería .-> Cobros
```

Los nombres de bases del diagrama corresponden a instalaciones nuevas; los identificadores técnicos y bases existentes se conservan.

| Proyecto | Responsabilidad | Módulos |
| --- | --- | --- |
| `OrqelithAuth` | Alta administrativa, login, MFA, sesiones, organizaciones, membresías y auditoría | Auth, Users, Roles, Organizaciones, Modulos, Estructura, Personal, Flujos, Auditoria |
| `OrqelithClientes` | Personas naturales y empresas | Personas, Empresas |
| `OrqelithCobros` | Cobros, pagos, abonos, saldo e historial | Cobros, Pagos, Conciliacion, Eventos, Idempotencia |
| `OrqelithCommon` | DTO y contratos comunes, JWT, middleware y excepciones | Security, Dto, Exceptions, Contracts |

Los módulos se organizan alrededor de `Controllers`, `Dto`, `Entities`, `Mapper`, `Repository` y `Services`; algunos controladores están en la raíz del módulo. Las interfaces y las dependencias se registran desde cada `Program.cs`.

## Flujos implementados

**Autenticación:** el alta administrativa autorizada crea cuentas Identity; el registro público se deniega; el login valida contraseña y estado activo, emite JWT y refresh token aleatorio. Se guarda el hash SHA-256 del refresh token, no su valor original. En la renovación, la revocación y la creación del nuevo token se ejecutan en una transacción, impidiendo consumir dos veces el mismo refresh token en concurrencia.

**Creación de cobros:** requiere JWT y encabezado `Idempotency-Key` (UUID). Primero valida la clave por organización y usuario; después consulta a Clientes por HTTP, comprueba que la persona esté activa y que el tipo del cobro coincida con el tipo de persona, y persiste el cobro junto al registro de idempotencia.

**Pagos y abonos:** se valida propiedad del cobro y saldo disponible. En una transacción local SQL se inserta un movimiento y se actualiza el saldo mediante operación condicionada. Un cambio concurrente de saldo revierte la operación.

```mermaid
sequenceDiagram
    participant U as Usuario autenticado
    participant C as API Cobros
    participant P as API Clientes
    participant BD as SQL Cobros
    U->>C: POST /api/cobros + JWT + Idempotency-Key
    C->>BD: Buscar clave por organización y usuario
    C->>P: GET /api/personas/{id}/cobro con JWT
    P-->>C: Persona resumida
    C->>BD: Guardar cobro y clave
    C-->>U: 201 + cobro
```

## Límites actuales

- Las referencias entre servicios (por ejemplo `Cobro.PersonaId`) son identificadores lógicos, sin claves foráneas entre bases.
- Clientes aplica aislamiento por organización derivada del contexto validado; los datos heredados sin tenant se mantienen fuera del alcance hasta conciliación autorizada.
- Cobros y Pagos requieren contexto de organización validado, incluso para Global, y aplican alcance de propietario para Operador/Consulta.
- No se identificó broker, bus de eventos, transacciones distribuidas o gateway desplegado en la versión revisada.
- Los servicios deben compartir configuración JWT coherente; Cobros reenvía el token del usuario al consultar Clientes.
- La fase administrativa Angular está implementada; las capacidades futuras y sus límites se registran en el [roadmap](ROADMAP.es.md).

## Administración empresarial y eventos

Auth administra la configuración modular y los flujos de aprobación (hasta dos etapas), estructura y cuentas personales. Clientes y Cobros consultan la admisión con el JWT del usuario, sin privilegio adicional. El Outbox de Cobros persiste `payment.recorded.v1` en la transacción del pago; no hay publicador ni broker. La conciliación es una consulta de consistencia, no un proceso bancario. Cada servicio revalida autorización; los avisos SignalR no sustituyen REST. El espacio personal es independiente de la organización. Ver [funcionalidades](../README.es.md#capacidades). El registro SignalR indexa las conexiones por organización en memoria; la validación remota de sesión previa a cada entrega y el monitor existente siguen siendo obligatorios. No hay caché de autorización ni fan-out a grupos sin validar. El Outbox se conserva como evidencia transaccional y de conciliación. Solo se marcará un evento como publicado cuando exista un consumidor y confirmación durable definidos; SignalR no constituye esa confirmación. No se incorpora un broker ni se elimina evidencia. Por decisión aprobada, el publicador externo Outbox se difiere hasta que exista un consumidor definido; SignalR distribuido se difiere hasta que se requieran varias instancias por servicio. El alcance actual usa una sola instancia por servicio.

## Decisiones de arquitectura

Tramavirel divide identidades (`OrqelithAuth`), clientes (`OrqelithClientes`) y obligaciones financieras (`OrqelithCobros`) porque representan contextos funcionales con reglas y modelos distintos. Los datos se almacenan en tres bases SQL Server independientes y una librería `OrqelithCommon` conserva contratos mínimos. La separación permite evolucionar las responsabilidades y comprobar su integración por HTTP. Los servicios están en una sola solución para simplificar el desarrollo local.

**No se sostiene que microservicios sean automáticamente superiores.** Desde el inicio requieren autenticación coherente, redes, observabilidad, migraciones coordinadas, manejo de caídas y operación independiente. Un monolito modular sería más económico para un MVP pequeño, y se reconsiderará si la operación distribuida no genera valor medible. Tramavirel elige por ahora los límites de dominio como un experimento arquitectónico documentado, no por demanda demostrada de escalado.

## Resiliencia y operación

## Comportamiento implementado actualmente

1. Si **Clientes** no responde al crear un cobro, `ClientesApiClient` agota su timeout de 10 segundos o captura un error HTTP y devuelve un error de dependencia. No se guarda el cobro: la validación de propietario/cliente ocurre antes del `SaveChanges`.
2. Si **Auth** no responde durante la validación de sesión de Clientes o Cobros, el request protegido es rechazado (*fail closed*) en un máximo configurado de 5 segundos por consulta a Auth. `GET /health` comprueba el proceso; `/health/ready` comprueba dependencias.
3. Si **SQL Server** no responde, las operaciones dependientes fallan; las transacciones de pagos/abonos protegen el estado frente a confirmaciones parciales. No hay orquestación de reintentos distribuidos ni broker.
4. El registro de cobros y pagos exige `Idempotency-Key` UUID para evitar duplicados cuando el cliente reintenta **con la misma clave y contenido**.

## Qué se espera implementar cuando Tramavirel se aloje en un servidor

- **Infraestructura:** conexiones cifradas TLS, configuración de certificados, secretos administrados, respaldos automáticos y restauración comprobada, SQL gestionado o redundante según SLA.
- **Observabilidad:** métricas de latencia/errores, logs estructurados centralizados, trazas distribuidas y alertas. Separar readiness (SQL/Auth/Clientes) de liveness (proceso activo).
- **Resiliencia HTTP:** timeouts por dependencia, circuit breakers, backoff con jitter y *bulkheads*. Reintentar automáticamente solo llamadas seguras/idempotentes; nunca duplicar pagos por retries indiscriminados.
- **Escalabilidad:** Auth de alta disponibilidad por depender de validación online en cada operación; analizar revocación distribuida y cachés con semántica de seguridad explícita antes de optimizar latencia.
- **Integridad eventual:** para eventos externos futuros, usar patrón outbox/inbox e idempotencia antes de incorporar mensajería. No introducir transacciones distribuidas como requisito del MVP.
- **Seguridad:** membresías por organización, auditoría, rotación de secretos, controles de proxy, mínimos privilegios para cada base, y pruebas de autorización multiusuario.

## Por qué NO se ha agregado todo mientras se desarrolla en SQL local

No existen cargas, SLA, infraestructura administrada ni tráfico suficientes para justificar broker, múltiples réplicas, un gateway productivo o circuit breakers complejos. Hacerlo ahora agregaría costes de mantenimiento, modos de fallo y dificultad de depuración sin evidencias de beneficio. Se implementan desde ya las invariantes importantes: autenticación, propiedad, transacciones, idempotencia y fallos cerrados. **La ubicación local no garantiza seguridad por sí sola**; antes de exponer el sistema a internet deben cumplirse los controles productivos.

## Compatibilidad técnica

Se conservan `Orqelith.sln`, las rutas y nombres de proyectos .NET, namespaces, ensamblados, configuración Angular/npm, identificadores y archivos Postman, Docker, workflows, rutas de API, cabeceras, cookies, claves de almacenamiento y MFA, JWT, bases existentes y migraciones. Para una instalación nueva, los nombres de base `TramavirelAuthDb`, `TramavirelClientesDb` y `TramavirelCobrosDb` se configuran sin renombrar las existentes. No efectuar un reemplazo global de Orqelith por Tramavirel. El nombre de GitHub y las carpetas locales se mantienen por compatibilidad. Las vistas de marca utilizan el PNG local.

Las tres variables de conexión vigentes son `TRAMAVIREL_AUTH_DB_CONNECTION_STRING`, `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING` y `TRAMAVIREL_COBROS_DB_CONNECTION_STRING`. Los demás identificadores se conservan; consulta [configuración privada](DEVELOPMENT.es.md).

La implementación consolidada reutiliza el orden del pipeline protegido y el transporte de validación remota de sesión entre HTTP y SignalR. Cada servicio conserva su persistencia, conectividad de salud y autorización de negocio. Consulta los [resultados de validación local](TESTING.es.md#resultados-de-validación-local).

## Estructura del repositorio

Los identificadores técnicos `Orqelith` se conservan. La raíz contiene la solución, configuración, licencia y políticas. Los proyectos poseen sus propios módulos y migraciones. Inventario de módulos de la versión revisada:

- `OrqelithAuth/Modules/`: `Asignaciones`, `Auditoria`, `Auth`, `EmailSecurity`, `EspacioPersonal`, `Estructura`, `Flujos`, `Geography`, `GestionUsuarios`, `MFA`, `Membresias`, `Modulos`, `Organizaciones`, `Password`, `Personal`, `Roles`, `Users`.
- `OrqelithClientes/Modules/`: `Empresas`, `Personas`.
- `OrqelithCobros/Modules/`: `Cobros`, `Conciliacion`, `Eventos`, `Idempotencia`, `Pagos`.

### Responsabilidades y convenciones

| Ruta | Responsabilidad |
|---|---|
| `Program.cs` | Composición DI, configuración, pipeline, autenticación/autorización, health y despacho de comandos offline de Auth (`AuthOfflineCommands`). |
| `Core/` | DbContext y factories EF específicas; validación/modelo central de cada API. |
| `Migrations/` | Migraciones y snapshots por base; aplicar explícitamente y revisar destino. |
| `Modules/Auth` | Identity, MFA, login, rotación, sesiones y cambio de contraseña. |
| `Modules/Organizaciones`, `Users`, `Roles`, `Auditoria` | Tenants, membresías, administración, políticas y auditoría. |
| `Modules/Modulos`, `Estructura`, `Personal`, `Flujos` | Admisión, unidades/sucursales, cuentas/espacios privados y aprobaciones. |
| `Personas`, `Empresas` | Clientes de la organización, no identidad de tenant. |
| `Cobros`, `Pagos`, `Conciliacion`, `Eventos` | Cobros y pagos transaccionales, conciliación y persistencia de eventos. |
| `Integrations/`, `Operations/` | Clientes HTTP y operaciones del servicio de Cobros. |
| `OrqelithCommon/Security`, `Middlewares`, `Exceptions` | Validación JWT, permisos, protección de sesión, límites y manejo uniforme de errores. |
| `Contracts`, `Dto`, `Events`, `Auditing`, `Realtime` | Contratos compartidos, DTO y utilidades de auditoría/tiempo real; sin DB común. |
| `frontend/src/app/core` | Estado de autenticación, configuración, servicios de API, interceptors y guards. |
| `features` | Componentes por funcionalidad, standalone, signals y rutas; administración Emerald. |
| `shared/ui`, `shared/directives`, `layout` | Elementos reutilizables y shell, no llamadas HTTP directas desde UI. |
| `frontend/package-lock.json`, `.husky`, `.prettierrc.json` | Dependencias reproducibles, hooks y formato. |
| `tests`, `frontend/*.json` | xUnit y configuración frontend/Vitest; los spec frontend residen con las fuentes. |
| `scripts`, `tools`, `.github/workflows` | Operación local, diagnóstico, CI y seguridad; no ejecutar escrituras sin verificar destino. |

### Incorporar un módulo

1. Definir propietario del dato, tenant, políticas y DTOs antes de crear tablas.
2. Añadir controladores del servicio, servicios de negocio, persistencia y tests; usar contratos compartidos solo cuando haya consumidores reales.
3. Crear migración EF incremental si cambia el modelo, revisar índices/concurrencia y rollback; no crear migraciones por formato.
4. Añadir ruta lazy/feature Angular, servicio HTTP y reutilizar UI existente; guard no sustituye autorización.
5. Actualizar documentación de API, colección Postman y casos negativos. Verificar formato, CI y auditorías antes del PR.
