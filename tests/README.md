# Pruebas automatizadas / Automated tests

xUnit: Auth, Clientes y Cobros / Auth, Clientes and Cobros.

Desde la raíz, sin SQL / From the root, without SQL:

```powershell
dotnet test Orqelith.sln --filter "Category!=SqlServer"
```

La integración SQL requiere una instancia local de pruebas aislada; nunca bases de trabajo. / SQL integration requires an isolated local test instance; never use working databases.

**Guías y resultados / Guides and results:** [Español](../docs/TESTING.es.md) · [English](../docs/TESTING.md).
