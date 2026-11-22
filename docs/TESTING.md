# Testing and quality

[Español](TESTING.es.md)

Three xUnit projects are under `tests/`, covering Auth, Customers and Charges. The repo also includes an **84-request** Postman suite, a separate **17-case POST security regression** collection and a local HTML SignalR demonstration. GitHub CI is defined at `.github/workflows/ci.yml`.

```powershell
dotnet restore Orqelith.sln
dotnet build Orqelith.sln -c Release
dotnet test Orqelith.sln -c Release --filter "Category!=SqlServer"
dotnet list Orqelith.sln package --vulnerable --include-transitive
```

SQL integration tests should only run with a **dedicated isolated local SQL database** using provided scripts; never use customer or unrelated SQL databases. Previously confirmed on the clean local copy: **81/81 non-SQL tests** and **8/8 isolated SQL Server integration tests** (**89/89** total). These runs were in the previously verified local environment, **not rerun for this documentation audit**. GitHub Actions `Backend CI` succeeded after commit `579975d`; CI runs non-SQL tests **only**. These results do not certify production readiness.

Before publishing, validate clean install, 401/403/404 and A/B tenant isolation regressions, NuGet advisories, secret scanning, and the SignalR HTML with the current backend. Email delivery end-to-end has not been verified.
