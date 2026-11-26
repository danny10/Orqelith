> **Estado vigente (25/11/2026):** [Aceptación técnica y checklist de producción](ACCEPTANCE-2026-11-25.es.md). 225/225 pruebas automatizadas, cero fallidas u omitidas; auditorías NuGet/npm previas sin vulnerabilidades detectadas (antes del ajuste refresh). Este corte sustituye cifras y pendientes históricos contradictorios.

# Arquitectura

## Estilo y propiedad de los datos

Orqelith utiliza .NET 10 con tres APIs ASP.NET Core y una biblioteca compartida. Cada API tiene su `DbContext` y su base SQL Server; `OrqelithCommon` comparte contratos y componentes transversales, **no** una base de datos.

```mermaid
flowchart LR
    Cliente[Angular Admin / consumidor API] --> Auth[OrqelithAuth]
    Cliente --> Personas[OrqelithClientes]
    Cliente --> Cobros[OrqelithCobros]
    Cobros -->|HTTP GET persona con token Bearer| Personas
    Auth --> A[(OrqelithAuthDb)]
    Personas --> B[(OrqelithClientesDb)]
    Cobros --> C[(OrqelithCobrosDb)]
    Comun[OrqelithCommon] -. librería .-> Auth
    Comun -. librería .-> Personas
    Comun -. librería .-> Cobros
```

| Proyecto | Responsabilidad | Módulos |
| --- | --- | --- |
| `OrqelithAuth` | Alta administrativa, login, MFA, sesiones, organizaciones, membresías y auditoría | Auth, Users, Roles |
| `OrqelithClientes` | Personas naturales y empresas | Personas, Empresas |
| `OrqelithCobros` | Cobros, pagos, abonos, saldo e historial | Cobros, Pagos |
| `OrqelithCommon` | DTO y contratos comunes, JWT, middleware y excepciones | Security, Dto, Exceptions, Contracts |

Los módulos se organizan alrededor de `Controllers`, `Dto`, `Entities`, `Mapper`, `Repository` y `Services`; algunos controladores están en la raíz del módulo. Las interfaces y las dependencias se registran desde cada `Program.cs`.

## Flujos implementados

**Autenticación:** el alta administrativa autorizada crea cuentas Identity; el registro público se deniega; el login valida contraseña y estado activo, emite JWT y refresh token aleatorio. Se guarda el hash SHA-256 del refresh token, no su valor original. En la renovación, la revocación y la creación del nuevo token se ejecutan en una transacción, impidiendo consumir dos veces el mismo refresh token en concurrencia.

**Creación de cobros:** requiere JWT y encabezado `Idempotency-Key` (UUID). Primero valida la clave por usuario; después consulta a Clientes por HTTP, comprueba que la persona esté activa y que el tipo del cobro coincida con el tipo de persona, y persiste el cobro junto al registro de idempotencia.

**Pagos y abonos:** se valida propiedad del cobro y saldo disponible. En una transacción local SQL se inserta un movimiento y se actualiza el saldo mediante operación condicionada. Un cambio concurrente de saldo revierte la operación.

```mermaid
sequenceDiagram
    participant U as Usuario autenticado
    participant C as API Cobros
    participant P as API Clientes
    participant BD as SQL Cobros
    U->>C: POST /api/cobros + JWT + Idempotency-Key
    C->>BD: Buscar clave por usuario
    C->>P: GET /api/personas/{id} con JWT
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
- Ventas, inventario, facturación electrónica y las interfaces comerciales completas siguen pendientes; la fase administrativa Angular está implementada.
