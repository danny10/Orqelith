# Local setup and configuration — Windows

[Español](SETUP.es.md)

## Requirements

.NET 10 SDK; local SQL Server 2022 Developer/Express or compatible with **Windows Authentication** and `CREATE DATABASE` permissions; PowerShell 5.1+; browser and Postman. SSMS, Git and Visual Studio are recommended but optional. Keep any existing third-party SQL/SSMS connection untouched; configure a **separate local Orqelith connection**.

## First-time setup only

1. Choose a local SQL instance without existing `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb`.
2. From the solution root:

   ```powershell
   dotnet --info
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer "localhost"
   ```

   Use `-SqlServer ".\SQLEXPRESS"` for named local instances. The script refuses an existing database unless you deliberately authorize migrations with `-AllowExisting`, and never overwrites existing private settings. It generates one shared private JWT signing key and applies each context's EF migrations.
3. With Auth stopped, bootstrap the first administrator (private prompt; never hardcode secrets):

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
   ```

4. Launch the APIs:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
   ```

5. Swagger: `http://localhost:5101/swagger` Auth, `:5102/swagger` Customers, `:5103/swagger` Charges. Health: `/health`; dependency readiness: `/health/ready`.
6. Import the main Postman collection plus `postman/Orqelith.postman_environment.example.json`. Duplicate and fill your **private local** environment, activate MFA where required and follow the [Postman walkthrough](POSTMAN.md).

## Manual setup

Each service needs an **untracked** `appsettings.Development.json` created from `appsettings.Development.example.json`, containing its own SQL connection and the **same** JWT signing key/issuer/audience across all three APIs. Supported environment variables include `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING`, `COBROS_DB_CONNECTION_STRING` and `Jwt__Key`.

```powershell
dotnet tool restore
dotnet ef database update --project OrqelithAuth --startup-project OrqelithAuth --context AuthDbContext
dotnet ef database update --project OrqelithClientes --startup-project OrqelithClientes --context ClientesDbContext
dotnet ef database update --project OrqelithCobros --startup-project OrqelithCobros --context CobrosDbContext
```

**Troubleshooting:** A `401` may mean no tenant context or a revoked session; select your tenant or log in again. An out-of-tenant `404` is expected. The `http` launch profiles are retained under each service's `Properties/launchSettings.json`. Avoid the initial setup script when databases already exist. Email confirmation/password recovery need a functioning Mailpit/SMTP setup to be verified end to end.

**Docker:** optional infrastructure configuration, not a fully automated first-run workflow; migrations and bootstrap still require manual preparation.
