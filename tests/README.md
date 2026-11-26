# Pruebas automatizadas / Automated tests

Esta solución **ya incluye proyectos xUnit** para Auth, Clientes y Cobros, con pruebas unitarias/servicios y escenarios SQL aislados. / This solution **already includes xUnit projects** for Auth, Clientes and Cobros, with unit/service tests and isolated SQL scenarios.

**Guías completas / Full guides:** [Español](../docs/TESTING.es.md) · [English](../docs/TESTING.md)

Pruebas sin SQL / Non-SQL tests:

```powershell
dotnet test Orqelith.sln --filter "Category!=SqlServer"
```

Las pruebas SQL están desactivadas por defecto, requieren configuración explícita y crean/eliminan bases temporales **solo sobre instancia local de pruebas**. No ejecutarlas sobre bases de trabajo. / SQL tests are disabled by default, require explicit configuration and create/delete temporary databases **only on a local test instance**. Never run on working databases.

Los 69 casos no SQL mencionados en los README principales reflejan una ejecución previamente confirmada por el desarrollador, no una nueva prueba realizada durante esta actualización documental. / The 69 non-SQL results in the main READMEs reflect an earlier developer-confirmed run, not a new run during this documentation update.
