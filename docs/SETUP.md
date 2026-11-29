> **Current reference (2026-11-29):** [Identity, compatibility and baseline evidence](IDENTITY.md). Baseline `c2a1702` (PR #23) has confirmed local Release build and prior CI results (329 non-SQL backend tests and 33 SQL tests); the rebranding still requires validation. Earlier cutoffs are retained as historical evidence.

> **Historical E1-R9 / E6 status (2026-11-29):** 12/12 blocks and 40/40 P01–P03 requests passed; 551/551 non-SQL automated tests. See [record and pending items](VALIDACION-E1-R9.md). C# formatting and clean E5 source Gitleaks scan passed; original installation updated, 34/34 migrations and local startup confirmed. Earlier figures are historical. Hosted CI, Git history scan, CodeQL, isolated SQL tests, clean install and production remain pending.

# Fresh local installation — Windows, without Docker

[Español](SETUP.es.md) · [Index](INDEX.md)

Baseline `400adab`, PR #10. Static review only; a fresh Windows/SQL Server installation has not yet been run. SMTP and Mailpit are not required.


> The product identity is Tramavirel. Paths, solution/database names and configuration identifiers containing `Orqelith` are intentional. Do not rename them or run migrations for the rebranding. The GitHub link keeps the previous name until the owner renames the repository.

## 1. Requirements and checkout

Install Git for Windows, .NET 10 SDK (not merely runtime), SQL Server 2022 Developer or Express, Node.js 26.13.1 (project reference version) and Postman from their official distributors. SSMS is optional but useful. In SQL Server setup select Database Engine Services and Windows Authentication, add your local development account as an administrator of the dedicated instance. Do not use that privilege level for a production runtime. Angular/CLI/Material 22.3.0 and Vitest 4.1.12 are resolved by the frontend lockfile; do not install a different global CLI. Docker, WSL and Visual Studio are not required. From a new directory in PowerShell:

```powershell
Set-Location $HOME
git clone https://github.com/danny10/Orqelith.git
Set-Location .\Orqelith
git --no-pager log -1 --oneline
dotnet --version
node --version
npm.cmd --version
git --version
```

Use your GitHub authentication if necessary, never a token in the URL. All remaining root commands assume the directory containing `Orqelith.sln`.

## 2. SQL Server and environment variables

In SQL Server Configuration Manager verify the SQL service is Running. In SSMS select Database Engine, Windows Authentication, `localhost` (default instance) or `localhost\SQLEXPRESS` (if that is your installed instance). Use an isolated instance. Check that none of the following databases exist:

```sql
SELECT name FROM sys.databases
WHERE name IN (N'OrqelithAuthDb', N'OrqelithClientesDb', N'OrqelithCobrosDb');
```

If any row appears, STOP. Use an isolated fresh instance or the existing-installation upgrade path, never delete databases to proceed. The three service-specific connection variables map to Auth, Customers and Charges databases respectively. In the root terminal, select the verified local instance:

```powershell
$server = 'localhost'
$env:AUTH_DB_CONNECTION_STRING = "Server=$server;Database=OrqelithAuthDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
$env:CLIENTES_DB_CONNECTION_STRING = "Server=$server;Database=OrqelithClientesDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
$env:COBROS_DB_CONNECTION_STRING = "Server=$server;Database=OrqelithCobrosDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
```

For Express change `$server` before running this block. These process variables are inherited by child processes, not independent consoles. If the Windows account is dedicated to this installation, you may persist the non-secret Windows-auth values at user scope:

```powershell
foreach ($name in 'AUTH_DB_CONNECTION_STRING','CLIENTES_DB_CONNECTION_STRING','COBROS_DB_CONNECTION_STRING') {
    [Environment]::SetEnvironmentVariable($name, [Environment]::GetEnvironmentVariable($name, 'Process'), 'User')
}
```

Alternatively search Windows for “Edit environment variables for your account”, choose New under User variables and enter each exact name and matching connection string. Reopen terminals. Do not define a common `ConnectionStrings__DefaultConnection` for all three services. Persistent Windows variables are not encrypted. Verify server/database only, not secret values:

```powershell
foreach ($name in 'AUTH_DB_CONNECTION_STRING','CLIENTES_DB_CONNECTION_STRING','COBROS_DB_CONNECTION_STRING') {
    $value = [Environment]::GetEnvironmentVariable($name, 'Process')
    if ([string]::IsNullOrWhiteSpace($value)) { throw "Variable no configurada: $name" }
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($value)
    Write-Host "$name -> $($builder['Data Source']) / $($builder['Initial Catalog'])"
}
```

To remove a known obsolete user variable use `[Environment]::SetEnvironmentVariable('NAME', $null, 'User')`; use `Remove-Item Env:\NAME` for the current process only. Do not remove other installations' configuration. `TrustServerCertificate=True` is for local development only; production needs trusted TLS and least-privilege accounts. SQL authentication is an alternative if mixed mode is enabled; use a dedicated login and a privately constructed connection string (`User ID`, `Password`, `Encrypt=True`), never paste passwords into command history or persist them in user variables. The automatic setup only supports Windows authentication. This SQL-auth alternative was not exercised.

## 3. Private settings and JWT

All three Program.cs files prefer the service-specific environment variable to configured `ConnectionStrings:DefaultConnection`. EF design factories prefer the service-specific variable, then `ConnectionStrings__DefaultConnection`, then the local default. They do not read User Secrets. Thus a correct JSON file alone does not prove the migration destination. ASP.NET Core development configuration ordinarily loads appsettings, Development JSON, User Secrets, environment and command line in ascending precedence; inspect overrides before proceeding. Do not use shared User Secrets from another checkout (same UserSecretsId). The private files are Git-ignored. Generate one random shared key per installation, never reuse another environment's key. Issuer `OrqelithAuth`, audience `OrqelithApis`; minimum 32 UTF-8 bytes for HS256. From the configured root terminal:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $services = @(
        @{Name='OrqelithAuth'; Variable='AUTH_DB_CONNECTION_STRING'},
        @{Name='OrqelithClientes'; Variable='CLIENTES_DB_CONNECTION_STRING'},
        @{Name='OrqelithCobros'; Variable='COBROS_DB_CONNECTION_STRING'}
    )
    foreach ($s in $services) {
        if (Test-Path "$($s.Name)\appsettings.Development.json") { throw "Configuración privada existente: $($s.Name)" }
        if (-not (Test-Path "$($s.Name)\appsettings.Development.example.json" -PathType Leaf)) { throw "Falta plantilla: $($s.Name)" }
        if ([string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($s.Variable,'Process'))) { throw "Falta variable: $($s.Variable)" }
    }
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $key = [Convert]::ToBase64String($bytes)
    try {
        foreach ($s in $services) {
            $file = "$($s.Name)\appsettings.Development.json"
            $json = Get-Content "$($s.Name)\appsettings.Development.example.json" -Raw | ConvertFrom-Json
            $json.ConnectionStrings.DefaultConnection = [Environment]::GetEnvironmentVariable($s.Variable,'Process')
            $json.Jwt.Key = $key
            if ($s.Name -eq 'OrqelithAuth') {
                $json | Add-Member -NotePropertyName Mail -NotePropertyValue ([PSCustomObject]@{SecurityFlowsEnabled=$false}) -Force
                $mfaDir = Join-Path $env:LOCALAPPDATA ('Orqelith\MfaKeys-' + [Guid]::NewGuid().ToString('N'))
                $json | Add-Member -NotePropertyName Security -NotePropertyValue ([PSCustomObject]@{MfaKeyDirectory=$mfaDir}) -Force
            }
            [IO.File]::WriteAllText((Join-Path (Get-Location).Path $file), ($json | ConvertTo-Json -Depth 20), [Text.UTF8Encoding]::new($false))
            Write-Host "Configuración privada creada: $($s.Name)"
        }
    } finally { $key = $null; [Array]::Clear($bytes,0,$bytes.Length) }
}
```

Never rerun on an existing installation; key rotation invalidates sessions. All three csproj files already declare UserSecretsId. If using User Secrets instead of storing the JWT key in private JSON, leave `Jwt.Key` empty in all three private JSON files, then generate one shared key and store it as follows:

```powershell
# Solo instalacion nueva / fresh installation only; do not run after starting APIs.
$bytes = New-Object byte[] 48
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
$key = [Convert]::ToBase64String($bytes)
try {
foreach ($project in 'OrqelithAuth','OrqelithClientes','OrqelithCobros') {
    dotnet user-secrets set 'Jwt:Key' $key --project $project
    if ($LASTEXITCODE -ne 0) { throw "No se pudo configurar $project" }
}
} finally { $key = $null; [Array]::Clear($bytes,0,$bytes.Length) }
```

Keep the required Development files (the launcher and bootstrap check for them), but do not duplicate the key across providers. CLI arguments may be visible to local processes temporarily; do not type literal secrets or publish `dotnet user-secrets list` output. User Secrets are not encrypted. Verify that environment overrides do not point to another installation. `.env.example` is for optional Docker. SMTP/Mailpit are not prerequisites; delivery, invitation and reset flows remain unavailable with `Mail:SecurityFlowsEnabled=false`.

## 4. Restore, build and migrate

From the same root terminal with verified SQL variables:

```powershell
dotnet restore Orqelith.sln
dotnet tool restore
dotnet build Orqelith.sln -c Release --no-restore
```

Stop at any error. EF CLI 10.0.15 comes from `.config/dotnet-tools.json`. Apply existing migrations one at a time; do not generate an InitialCreate migration:

```powershell
dotnet ef database update --project OrqelithAuth --startup-project OrqelithAuth --context AuthDbContext
```

```powershell
dotnet ef database update --project OrqelithClientes --startup-project OrqelithClientes --context ClientesDbContext
```

```powershell
dotnet ef database update --project OrqelithCobros --startup-project OrqelithCobros --context CobrosDbContext
```

In SSMS open each database and run `SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;`. E6 expected counts: Auth 18, Customers 7, Charges 9 (34 total). The final migrations are `20261128020000_ConcurrenciaMembresias`, `20261128010000_ConcurrenciaClientes` and `20261128010100_ConcurrenciaCobros`, respectively. Verify IDs as well as counts. Stop on failure; do not blindly run Down or repeat.

## 5. First Global Administrator (offline)

Keep Auth stopped; run from the root after migrating:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
```

Enter a new email you control and a strong password (at least 12 characters, four distinct characters, upper/lower case, digit and symbol). The script prompts privately and temporarily sets bootstrap variables. `--bootstrap-global` creates an active, email-confirmed user, assigns `AdministradorGlobal`, records `BOOTSTRAP_GLOBAL` and refuses a second Global via bootstrap. There is no default credential or public bootstrap API. Never manipulate Identity tables manually. Expected console message: `Administrador Global creado. Active MFA antes de administrar organizaciones.`

## 6. Run APIs and verify readiness

Open three separate child terminals from the configured process, or run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1` from root. It opens three API windows, not Angular. Check each terminal. Manual commands:

```powershell
dotnet run --project OrqelithAuth --launch-profile http
```

```powershell
dotnet run --project OrqelithClientes --launch-profile http
```

```powershell
dotnet run --project OrqelithCobros --launch-profile http
```

Check `/health` and `/health/ready` on ports 5101, 5102, 5103; expect HTTP 200. Health confirms process availability; readiness checks dependencies, not the identity of the SQL database. Swagger `/swagger` is Development only. Keep HTTP/Swagger off public networks. Do not expose development ports.

## 7. Postman and MFA

Import the collection and empty environment, select it, and follow [Postman](POSTMAN.md). Set local `adminEmail`, `adminPassword`, and `confirmarValidacion=BD_AISLADA_VERIFICADA` only after independently verifying isolated database targets. First login without MFA, setup TOTP in your authenticator, enable (204), then repeat login with the current code because enabling revokes sessions. Never export TOTP secret, passwords or tokens. Do not run all requests. Use administrative activation and change initial passwords; do not configure SMTP to make an old scenario work.

## 8. Angular

From root in a separate terminal:

```powershell
Set-Location .\frontend
npm.cmd ci
npm.cmd run build
npm.cmd start
```

Stop on install or build errors. Open `http://localhost:4200` and sign in with Global and TOTP. Angular uses the local proxy; no signing key in the browser. Commercial screens remain planned. For regular development run `npm.cmd run lint`, `npm.cmd run format:check`, `npm.cmd test` in frontend and `dotnet test Orqelith.sln --filter "Category!=SqlServer"` in root.

## 9. Diagnostics and existing installations

- `DataSource` PowerShell property error: baseline `SETUP_WINDOWS.ps1` contains this older assignment pattern. Use the manual route above, rather than retrying the assistant on existing databases. No script changes in this documentation update.
- SQL failure: verify instance, service, login permissions, destination and overrides; do not disable encryption indiscriminately.
- JWT 401: reauthenticate when revoked or expired; verify same issuer/audience/key and the current organization context. 403 means permission/context restriction, 404 may be isolation, 409 may be concurrency/idempotency, 429 means rate limiting. Identity locks accounts for 15 minutes after five failures. Avoid repeated login attempts; production rate limits require tuning.
- MFA: preserve `%LOCALAPPDATA%\Orqelith\MfaKeys` or configured `Security:MfaKeyDirectory` outside repository. DPAPI on Windows binds protection to account; do not delete keys to resolve errors.
- Existing installation: stop writes, backup code/private settings/MFA and all SQL databases, verify migration history and apply only pending migrations. Do not bootstrap, rotate JWT or overwrite config by default. See [backup and recovery](BACKUP-RECOVERY.md). Restore testing and fresh install remain pending. Do not run the new Postman collection against original data.
