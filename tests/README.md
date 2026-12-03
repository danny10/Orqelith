# Pruebas automatizadas / Automated tests

Esta solución **ya incluye proyectos xUnit** para Auth, Clientes y Cobros, con pruebas unitarias/servicios y escenarios SQL aislados. / This solution **already includes xUnit projects** for Auth, Clientes and Cobros, with unit/service tests and isolated SQL scenarios.

**Guías completas / Full guides:** [Español](../docs/TESTING.es.md) · [English](../docs/TESTING.md)

Pruebas sin SQL / Non-SQL tests:

```powershell
dotnet test Orqelith.sln --filter "Category!=SqlServer"
```

Las pruebas SQL están desactivadas por defecto, requieren configuración explícita y crean/eliminan bases temporales **solo sobre instancia local de pruebas**. No ejecutarlas sobre bases de trabajo. / SQL tests are disabled by default, require explicit configuration and create/delete temporary databases **only on a local test instance**. Never run on working databases.

Los proyectos contienen pruebas de reglas de negocio, autorización, aislamiento, concurrencia y persistencia. Los escenarios SQL verifican migraciones reales donde corresponde. / The projects contain tests for business rules, authorization, tenant isolation, concurrency and persistence. SQL scenarios verify real migrations where applicable.

GitHub Actions ejecuta integración SQL en push/PR; la ejecución manual exige `sql_tests=true`. / GitHub Actions runs SQL integration on push/PR; manual dispatch requires `sql_tests=true`. Consulta los resultados registrados en las guías completas. / See recorded results in the full guides.
