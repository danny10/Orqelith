# Modelo de datos y migraciones

[English](DATA-MODEL.md)

Orqelith no utiliza una única base compartida: mantiene **tres contextos EF Core separados**, con migraciones versionadas por microservicio.

| Base SQL | DbContext | Entidades o áreas principales |
| --- | --- | --- |
| `OrqelithAuthDb` | `AuthDbContext` | Identity/usuarios, roles, refresh tokens/sesiones, organizaciones, membresías, eventos de auditoría |
| `OrqelithClientesDb` | `ClientesDbContext` | Personas y empresas cliente, propietario/contexto de organización |
| `OrqelithCobrosDb` | `CobrosDbContext` | Cobros, pagos/movimientos e idempotencia; relación lógica con clientes del servicio Clientes |

**Decisiones:** nombres de columnas en SQL en formato mayúsculas separadas por guion bajo cuando corresponde; claves GUID, índices de acceso/listados, transacciones financieras, contexto organizacional proveniente del JWT. Un vínculo entre servicios no implica una foreign key SQL cruzando bases.

**Instalación:** aplicar migraciones existentes desde la guía [SETUP](SETUP.es.md), contra una instancia dedicada. **No** ejecutar actualizaciones sobre bases ajenas a Orqelith ni regenerar `InitialCreate` de una base ya migrada.

**Referencia autoritativa:** `OrqelithAuth/Core/AuthDbContext.cs`, `OrqelithClientes/Core/ClientesDbContext.cs`, `OrqelithCobros/Core/CobrosDbContext.cs` y sus carpetas `Migrations/`. Esta guía no reemplaza las definiciones de entidades y restricciones del código.
