# Estructura del proyecto

Árbol del commit `400adab`, no estructura propuesta. Las carpetas indicadas existen; algunos módulos sitúan el controlador directamente en su raíz.

La identidad visible es Tramavirel; se conserva este árbol técnico por compatibilidad. Los tres archivos de política nuevos están en la raíz.

```text
Orqelith/
├── Orqelith.sln
├── .config/
├── .github/workflows/
├── OrqelithAuth/
│   ├── Core/
│   ├── Data/
│   ├── Migrations/
│   ├── Modules/
│   │   ├── Auditoria/
│   │   ├── Auth/
│   │   ├── Estructura/
│   │   ├── Flujos/
│   │   ├── Modulos/
│   │   ├── Organizaciones/
│   │   ├── Personal/
│   │   ├── Roles/
│   │   ├── Users/
│   ├── Properties/
│   └── Program.cs
├── OrqelithClientes/
│   ├── Core/
│   ├── Migrations/
│   ├── Modules/
│   │   ├── Empresas/
│   │   ├── Personas/
│   ├── Properties/
│   └── Program.cs
├── OrqelithCobros/
│   ├── Core/
│   ├── Integrations/
│   ├── Migrations/
│   ├── Modules/
│   │   ├── Cobros/
│   │   ├── Conciliacion/
│   │   ├── Eventos/
│   │   ├── Pagos/
│   ├── Operations/
│   ├── Properties/
│   └── Program.cs
├── OrqelithCommon/
│   ├── Auditing/
│   ├── Constants/
│   ├── Contracts/
│   ├── Dto/
│   ├── Events/
│   ├── Exceptions/
│   ├── Extensions/
│   ├── Helpers/
│   ├── Middlewares/
│   ├── Operations/
│   ├── Realtime/
│   ├── Security/
├── frontend/
│   ├── public/
│   ├── src/app/
│   │   ├── core/
│   │   │   ├── api/
│   │   │   ├── auth/
│   │   │   ├── config/
│   │   │   ├── guards/
│   │   │   ├── interceptors/
│   │   ├── features/
│   │   │   ├── auth/
│   │   │   ├── branch-assignments/
│   │   │   ├── dashboard/
│   │   │   ├── errors/
│   │   │   ├── modules/
│   │   │   ├── organizations/
│   │   │   ├── personal-accounts/
│   │   │   ├── personal-space/
│   │   │   ├── profile/
│   │   │   ├── sessions/
│   │   │   ├── structure/
│   │   │   ├── workflows/
│   │   ├── layout/
│   │   ├── shared/
│   │   │   ├── directives/
│   │   │   ├── ui/
│   ├── docs/
│   ├── tools/
│   ├── package.json / package-lock.json
│   ├── angular.json / proxy.conf.json
│   └── .husky/
├── tests/
│   ├── OrqelithAuth.Tests/
│   ├── OrqelithClientes.Tests/
│   ├── OrqelithCobros.Tests/
├── docs/
├── postman/
├── scripts/
└── tools/
```

## Responsabilidades y convenciones

| Ruta | Responsabilidad |
|---|---|
| `Program.cs` | Composición DI, configuración, pipeline, autenticación/autorización, health y bootstrap offline en Auth. |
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

## Incorporar un módulo

1. Definir propietario del dato, tenant, políticas y DTOs antes de crear tablas.
2. Añadir controladores del servicio, servicios de negocio, persistencia y tests; usar contratos compartidos solo cuando haya consumidores reales.
3. Crear migración EF incremental si cambia el modelo, revisar índices/concurrencia y rollback; no crear migraciones por formato.
4. Añadir ruta lazy/feature Angular, servicio HTTP y reutilizar UI existente; guard no sustituye autorización.
5. Actualizar documentación de API, colección Postman y casos negativos. Verificar formato, CI y auditorías antes del PR.

[Arquitectura](ARCHITECTURE.es.md) · [Modelo de datos](DATA-MODEL.es.md) · [Frontend](FRONTEND.es.md) · [Instalación](SETUP.es.md)
