# Testing and quality

[Español](TESTING.es.md)

Three xUnit projects are under `tests/`, covering Auth, Customers and Charges. The repo also includes an **84-request** Postman suite, a separate **17-case POST security regression** collection and a local HTML SignalR demonstration. GitHub CI is defined at `.github/workflows/ci.yml`.

```powershell
dotnet restore Orqelith.sln
dotnet build Orqelith.sln -c Release
dotnet test Orqelith.sln -c Release --filter "Category!=SqlServer"
dotnet list Orqelith.sln package --vulnerable --include-transitive
```

SQL integration tests should only run with a **dedicated isolated local SQL database** using provided scripts; never use customer or unrelated SQL databases. The author previously reported **74 non-SQL and 8 isolated SQL passing tests**; these results have **not** been reproduced by this documentation export.

Before publishing, validate clean install, 401/403/404 and A/B tenant isolation regressions, NuGet advisories, secret scanning, and the SignalR HTML with the current backend. Email delivery end-to-end has not been verified.
