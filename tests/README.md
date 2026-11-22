# Pruebas automatizadas / Automated tests

Esta solución **ya incluye proyectos xUnit** para Auth, Clientes y Cobros, con pruebas unitarias/servicios y escenarios SQL aislados. / This solution **already includes xUnit projects** for Auth, Clientes and Cobros, with unit/service tests and isolated SQL scenarios.

**Guías completas / Full guides:** [Español](../docs/TESTING.es.md) · [English](../docs/TESTING.md)

Pruebas sin SQL / Non-SQL tests:

```powershell
dotnet test Orqelith.sln --filter "Category!=SqlServer"
```

Las pruebas SQL están desactivadas por defecto, requieren configuración explícita y crean/eliminan bases temporales **solo sobre instancia local de pruebas**. No ejecutarlas sobre bases de trabajo. / SQL tests are disabled by default, require explicit configuration and create/delete temporary databases **only on a local test instance**. Never run on working databases.

Los 69 casos no SQL mencionados en los README principales reflejan una ejecución previamente confirmada por el desarrollador, no una nueva prueba realizada durante esta actualización documental. / The 69 non-SQL results in the main READMEs reflect an earlier developer-confirmed run, not a new run during this documentation update.
<!-- ORQELITH-VALIDATION-20261122 -->
## Latest verified run / Ultima ejecucion verificada (2026-11-22)

- Non-SQL / Sin SQL: **81/81 passed / aprobadas**.
- Isolated SQL Server / SQL Server aislado: **8/8 passed / aprobadas**.
- Total: **89/89 passed / aprobadas** (local run / ejecucion local).
- GitHub Actions `verify`: **Success**, commit `9a7f5ef` (does not run SQL integration / no ejecuta integracion SQL).
- NuGet audit: no known vulnerable packages reported in configured sources / sin paquetes vulnerables conocidos reportados en los origenes configurados.
