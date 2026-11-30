# TRAMAVIREL — fresh Windows installation

[Español](SETUP.es.md) · [Home](../README.md) · [Index](INDEX.md)

**Integrated baseline: `17d1982` (2026-11-29).** This installation candidate still requires an actual clean Windows x64 run. Do not use this procedure to upgrade an existing installation or on a work-managed computer. For upgrades see [backup and recovery](BACKUP-RECOVERY.md). No schema change; JWT remains HS256 and RS256 is outside this delivery.

## 0. Before starting

You need internet access, permission to install the programs, your own Windows account, a clean test computer and a phone for multifactor authentication. The repository is private: obtain authorized GitHub access or the complete source ZIP supplied by its owner.

Open **Windows PowerShell** from the Start menu, not Command Prompt. Apart from installers that request elevation, run the application under your normal Windows account. Do not change the global execution policy, user/system environment variables, firewall or other projects' settings. Copy each PowerShell block as a whole, paste it into the terminal and press Enter. Stop on errors.

## 1. Install the programs

All seven download pages were opened by the owner on 2026-11-29. Versions are the reference at that cutoff. Setup requires Node.js 26.13.1 for this reproducible test and accepts SDK 10.0.x. Do not retain a vulnerable patch; verify any version change before repeating the test. Use a supported stable Postman and authenticator release.

| Program | Version / requirement | Official download |
|---|---|---|
| Git | 2.56.1 x64, required only for GitHub route | [Git for Windows](https://git-scm.com/install/windows) |
| .NET SDK | 10.0.404 x64; .NET 10 LTS SDK, not runtime only | [.NET 10](https://dotnet.microsoft.com/es-es/download/dotnet/10.0) |
| SQL Server | 2022 Express, database engine | [SQL Server 2022 Express](https://www.microsoft.com/es-mx/download/details.aspx?id=108838) |
| SSMS | 22, recommended for database inspection | [SQL Server Management Studio](https://learn.microsoft.com/es-es/ssms/install/install) |
| Node.js | 26.13.1 x64, includes npm 11.20.0 | [Node.js 26.13.1](https://nodejs.org/es/download/archive/v26.13.1) |
| Postman Desktop | Stable x64, API testing | [Postman](https://www.postman.com/downloads/) |
| Microsoft Authenticator | Stable Android/iOS, or other TOTP app | [Microsoft Authenticator](https://support.microsoft.com/es-es/authenticator/download-microsoft-authenticator) |

Visual Studio and Visual Studio Code are optional editors. The SDK contains the tools for building and running the backend; you do not need the IDE. Angular CLI, Angular Material 22.3.0, TypeScript and Vitest 4.1.12 are restored from the frontend lockfile using `npm ci`. ASP.NET Core/EF Core 10.0.15 and the local dotnet-ef 10.0.15 tool are specified by the repository. Do not install global Angular CLI or EF tools. Docker, WSL, SMTP and Mailpit are not needed.

### 1.1 Git (optional for ZIP)

Select **Git for Windows/x64 Setup**, not Portable or ARM64. Run the `.exe`, accept the license and keep the default options. If asked about PATH, choose Git from the command line and also from 3rd-party software. Finish the installation. Cloning/testing does not require configuring a Git author name.

![Actual Git download page, cropped from owner's screenshot, 2026-11-29](assets/install/git-windows.png)

### 1.2 .NET SDK

In the .NET download page, locate **SDK 10.0.404**, the Windows row, the Installers column and `x64`. Do not choose only ASP.NET Core Runtime or the compressed binary archives. Run the installer, choose Install, then Close. If you already have a newer compatible .NET 10 SDK patch, do not uninstall other SDKs; verify `dotnet --version` from the repository root.

### 1.3 SQL Server 2022 Express (required)

SQL Server stores the actual data. SSMS is a separate graphical administration tool.

1. Select your language and Download on the Express 2022 page. Run `SQL2022-SSEI-Expr.exe` (the filename can vary by language). Accept elevation only for the program installation.
2. Choose **Custom** to control the instance name. Download the media, open the installation center and choose **New SQL Server stand-alone installation**. Do not upgrade or add features to someone else's instance.
3. Confirm Express and accept the license if you agree. Address installation prerequisites. If Azure Extension appears, uncheck it: Azure Arc is not needed for this local test.
4. In Feature Selection, select **Database Engine Services**. Additional Analysis Services, Machine Learning, PolyBase and other optional services are not needed.
5. Under Instance Configuration, choose **Named instance** and enter `SQLEXPRESS`. If that instance already contains other projects, stop and use a clean dedicated test computer/instance instead.
6. Keep the recommended service account and Automatic startup for SQL Server. Do not open firewall ports, enable remote access or change other services' accounts.
7. In Database Engine Configuration, select **Windows Authentication Mode**, then **Add Current User** as administrator of this development instance. Do not enable `sa` or mixed mode for this route.
8. Review Express 2022, SQLEXPRESS, Database Engine and Windows Authentication, then choose Install. Verify success, close and restart if prompted.

See [Microsoft's SQL Server 2022 installation wizard](https://learn.microsoft.com/es-es/sql/database-engine/install-windows/install-sql-server-from-the-installation-wizard-setup?view=sql-server-ver16#instalar-sql-server-2022) for the actual screens and choices. In a new Windows PowerShell window (any folder):

```powershell
Get-Service -Name 'MSSQL$SQLEXPRESS'
```

Expected: `Running`. If stopped, open Start → Services → SQL Server (SQLEXPRESS) → Start. If the service is missing, check the installed instance name.

### 1.4 SQL Server Management Studio 22 (recommended)

Click Download SQL Server Management Studio 22 installer and run `vs_SSMS.exe`. Select the basic SSMS installation, not unrelated development workloads. It may use a Visual Studio-style installer; the Visual Studio IDE is not required.

Launch SSMS from Start. If necessary, choose Object Explorer → Connect → Database Engine. Set:

| Field | Value |
|---|---|
| Server type (if displayed) | Database Engine |
| Server name | `localhost\SQLEXPRESS` |
| Authentication | Windows Authentication |
| Database | Default (`master`) |
| Encryption | Mandatory |
| Trust Server Certificate | Only if needed for this self-signed local development connection |

![Official connection dialog screenshot (Microsoft Learn)](https://learn.microsoft.com/es-es/ssms/quickstarts/media/ssms-connect-query-sql-server/ssms-21-modern-connection-dialog-preview.png) shows SSMS 21 as a visual reference; the appearance can vary. See [official illustrated connection tutorial](https://learn.microsoft.com/es-es/ssms/quickstarts/ssms-connect-query-sql-server#conexión-a-una-instancia-de-sql-server).

Choose Connect. Click New Query, paste and press F5:

```sql
SELECT @@SERVERNAME AS ServerName,
       SERVERPROPERTY('ProductVersion') AS ProductVersion,
       SERVERPROPERTY('Edition') AS Edition;
SELECT name FROM sys.databases
WHERE name IN (N'TramavirelAuthDb', N'TramavirelClientesDb', N'TramavirelCobrosDb',
               N'OrqelithAuthDb', N'OrqelithClientesDb', N'OrqelithCobrosDb');
```

SQL Server 2022 version starts with `16.`; edition should be Express. The second query must return **zero rows**, including historical names. If any target exists, stop; do not delete it. The installer will create the three databases. A dedicated SQL Server 2022 Developer default instance is also suitable for development; use `localhost` instead of `localhost\SQLEXPRESS` and adjust command 1. Express is the primary route here.

### 1.5 Node.js and npm

Scroll to Installer Packages and select `node-v26.13.1-x64.msi`, not a Binary Downloads ZIP. Run the MSI, accept the license, keep Node runtime, npm and Add to PATH. Do not select automatic installation of additional native build tools (Python, Chocolatey, Build Tools). Install and Finish.

### 1.6 Postman and authenticator

Download **The Postman app → Windows x64**, not the CLI or plugins. Install the desktop app. Do not export or sync secrets. On your phone choose Android or iOS from the official Authenticator page and install via the official store. Do not add a TOTP account until section 6. Another compatible TOTP app is acceptable.

### 1.7 Verify the tools

Close old terminals and open a new Windows PowerShell window (any folder):

```powershell
dotnet --version
node --version
npm.cmd --version
```

Reference output: `10.0.404` (SDK 10.0.x), `v26.13.1`, `11.20.0`. If using Git, also run `git --version` (reference `git version 2.56.1.windows.1`; suffix may vary). If a command is missing, verify installation and open a new terminal. Do not automatically install another version or manually change the global PATH.

## 2. Obtain the source code

Choose only one route. This guide uses the folder `TRAMAVIREL` under your Windows home (`$HOME`). Never overwrite an existing copy.

**A. ZIP (recommended for the candidate before merge):** save the complete source ZIP supplied by the owner, not the changes-only ZIP or private continuity package. In File Explorer, right-click the ZIP → Extract All. In PowerShell run `(Join-Path $HOME 'TRAMAVIREL')` and paste that destination into the extraction dialog. If the folder already exists, use a new one. The extracted root contains `Orqelith.sln`, `scripts`, `frontend`, the three projects and `docs`. If extraction created an extra nested folder, navigate to the folder containing the solution.

**B. GitHub (after this revision is integrated):** in a normal terminal:

```powershell
Set-Location $HOME
if (Test-Path .\TRAMAVIREL) { throw 'TRAMAVIREL already exists; do not overwrite.' }
git clone https://github.com/danny10/Orqelith.git TRAMAVIREL
if ($LASTEXITCODE -ne 0) { throw 'Repository download failed.' }
Set-Location .\TRAMAVIREL
git --no-pager log -1 --oneline
```

Authorize your GitHub account if required; never put tokens in the URL. The URL and internal project identifiers retain historical names for compatibility. Before merge the remote may not include this candidate.

For either route, in Windows PowerShell:

```powershell
Set-Location (Join-Path $HOME 'TRAMAVIREL')
Get-Location
Test-Path .\Orqelith.sln
Test-Path .\scripts\SETUP_WINDOWS.ps1
```

Both checks must return `True`. If you selected a different directory, navigate there first. **Run all setup and startup commands from this root, not `frontend` or `scripts`.**

## 3. Command 1 — install and configure

From the root, with SQL Server running and no conflicting environment variables from other projects, copy and paste:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer 'localhost\SQLEXPRESS'
```

Execution-policy bypass applies only to the invoked PowerShell process, not global policy. For the default SQL instance use `-SqlServer 'localhost'`. Do not use `-AllowExisting` or `01_PrepararBases.ps1` for fresh installation. The script checks targets before restoring/building, restores local dependencies, builds .NET Release and Angular, generates a random Windows DPAPI-protected JWT key, prepares private configuration and applies existing migrations. There is no SQL password to enter. Do not use the development SQL administrator account in production.

| Environment variable (API/EF process only) | New database | Expected migrations |
|---|---|---:|
| `AUTH_DB_CONNECTION_STRING` | `TramavirelAuthDb` | 18 |
| `CLIENTES_DB_CONNECTION_STRING` | `TramavirelClientesDb` | 7 |
| `COBROS_DB_CONNECTION_STRING` | `TramavirelCobrosDb` | 9 |
| Total | | 34 |

**No manual environment setup is needed.** The following exact examples are only for a technician performing manual EF work in a separate verified terminal, not before the assistant or startup. Close that terminal when finished. EF design-time factories do not read the private JSON files and can fall back to a historical target if variables are omitted.

```powershell
$env:AUTH_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelAuthDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:CLIENTES_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelClientesDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:COBROS_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelCobrosDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
foreach ($name in 'AUTH_DB_CONNECTION_STRING','CLIENTES_DB_CONNECTION_STRING','COBROS_DB_CONNECTION_STRING') {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new([Environment]::GetEnvironmentVariable($name,'Process'))
    Write-Host "$name -> $($builder['Data Source']) / $($builder['Initial Catalog'])"
}
```

For a default instance replace `localhost\SQLEXPRESS` with `localhost` in all three strings. Do not set user/system variables or a common `ConnectionStrings__DefaultConnection`. `TrustServerCertificate=True` is for this local development connection only, never production.

The setup script checks counts 18, 7 and 9 and prints `TRAMAVIREL setup complete` only on success. Refresh Databases in SSMS and execute:

```sql
SELECT N'Auth' AS Service, COUNT(*) AS Migrations FROM TramavirelAuthDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Clientes', COUNT(*) FROM TramavirelClientesDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Cobros', COUNT(*) FROM TramavirelCobrosDb.dbo.__EFMigrationsHistory;
```

Expected: `Auth 18`, `Clientes 7`, `Cobros 9`. Verify migration IDs in each `__EFMigrationsHistory`: latest Auth `20261128020000_ConcurrenciaMembresias`, Clientes `20261128010000_ConcurrenciaClientes`, Cobros `20261128010100_ConcurrenciaCobros`. Do not create new migrations or tables manually. A failure can leave partial private files/databases; do not delete or retry blindly. Preserve a redacted error and request review.

**Private configuration:** each `appsettings.Development.json` contains the database connection and is ignored by Git. `secrets.tramavirel.json` (root, excluded from Git and Docker) stores the DPAPI-encrypted JWT key, which is decrypted only in the local API process setup. Do not transfer this file to another Windows account/computer. The unique MFA directory lives under `%LOCALAPPDATA%\TRAMAVIREL`; do not delete or share it. Existing databases, JWT identifiers and namespaces are unchanged. If another installation's User Secrets or overriding environment variables are detected, stop and use a clean Windows account; do not delete them.

## 4. Command 2 — create the Global Administrator

With all three databases verified and Auth stopped, from the root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
```

At the email prompt enter your own email, or `admin@tramavirel.test` exclusively as a fictional local test account with no real email delivery. Press Enter. Choose a unique password with at least 12 characters, 4 distinct characters, uppercase, lowercase, number and symbol. Password entry is hidden. Press Enter and save it in your personal password manager. There is no universal default password.

The offline bootstrap creates one active, confirmed user, assigns `AdministradorGlobal`, records the audit and rejects creation of a second Global through this route. Expected message: `Administrador Global creado. Active MFA antes de administrar organizaciones.` Do not insert users through SQL or repeat the bootstrap when a Global exists. Your Windows SQL login and the TRAMAVIREL Global Administrator are different accounts.

## 5. Command 3 — start everything

From the root, in a new terminal if you used another for the manual variables:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
```

Four terminals titled TRAMAVIREL open (Auth, Clientes, Cobros, Angular). Leave them open. Wait for each API's listening message and Angular's local URL. Stop if any fails. The launcher checks occupied ports and does not terminate unrelated processes. No JWT is printed or provided to Angular.

| Service | Development URL |
|---|---|
| TRAMAVIREL | http://localhost:4200 |
| Auth Swagger | http://localhost:5101/swagger |
| Clientes Swagger | http://localhost:5102/swagger |
| Cobros Swagger | http://localhost:5103/swagger |

In a separate terminal (any folder), verify six endpoints:

```powershell
foreach ($port in 5101,5102,5103) {
    foreach ($path in 'health','health/ready') {
        $url = "http://localhost:$port/$path"
        $result = Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 10
        Write-Host "$url -> $($result.StatusCode)"
    }
}
```

All should return 200. Health checks do not replace SQL destination verification in section 3. Do not expose local HTTP or Swagger in production. Open `http://localhost:4200` in your browser.

## 6. First login and MFA

1. Enter the email/password you created. Open your account menu → **Seguridad de mi cuenta** (Account Security; `/seguridad` when authenticated).
2. In multifactor authentication, enter your password and click **Configurar autenticador**. A TOTP key appears; never share or screenshot it.
3. In the phone authenticator, add an Other/TOTP account manually using that key. If manual key entry is not available, use another compatible TOTP app. Keep automatic phone time enabled.
4. Enter the current six-digit code and click **Activar MFA**. Earlier sessions close; log in again with email, password and current code. Global MFA must remain enabled.
5. Check the dashboard and organizations. Fresh databases contain no existing business data; use fictional test records. Email recovery is disabled for this route.

Alternatively activate MFA using Postman requests 01.01–01.04 in the [testing guide](../postman/TESTING-GUIDE.md). If MFA is already active, **do not repeat 01.02/01.03**; start at 01.04. Never share screenshots of tokens, passwords or MFA secrets.

## 7. Postman verification

In Postman Desktop, Import both files under `postman`: `Orqelith.postman_collection.json` and `Orqelith.postman_environment.example.json`. Select the imported environment. Set local `adminEmail`, `adminPassword`, `adminCodigoMfa` (current code, not TOTP secret), `authUrl=http://localhost:5101`, `clientesUrl=http://localhost:5102`, `cobrosUrl=http://localhost:5103`. Do not sync or export credentials/tokens.

Run 00.01–00.06, then 01.04 if MFA is enabled, then 01.05, 01.06 and 01.07 (expected status codes in the index). If MFA is not active, follow 01.01–01.04. Before writes set `confirmarValidacion=BD_AISLADA_VERIFICADA` only after verifying all three actual targets. That variable is not an automatic SQL destination check. Follow the [Postman guide](POSTMAN.md) and [request index](../postman/TESTING-GUIDE.md). Do not run the global Runner or blindly retry financial writes.

## 8. Daily use: stop and restart

Sign out in the browser. Press `Ctrl+C` in each of the four TRAMAVIREL terminals; confirm if npm asks whether to terminate the job. When the prompt returns, type `exit`. Do not use `taskkill /IM dotnet.exe` or kill all Node processes. SQL Server remains a Windows service; you can shut down normally.

The next day open Windows PowerShell:

```powershell
Set-Location (Join-Path $HOME 'TRAMAVIREL')
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
```

Open `http://localhost:4200`. Do not rerun commands 1 and 2, reinstall dependencies or regenerate JWT keys. After an authorized code update, use the upgrade/dependency procedure before starting. Historical databases `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb` **are not renamed or migrated automatically**; scripts naming those databases are not instructions for a fresh installation.

## 9. Troubleshooting and security

| Issue | Action |
|---|---|
| Missing SDK/Node | Install indicated version and open a new terminal. |
| SQL connection fails | Verify `MSSQL$SQLEXPRESS`, instance, Windows user and permissions. Do not enable remote access. |
| `DataSource` error | Candidate uses canonical `SqlConnectionStringBuilder` keys; verify candidate version and record any error. |
| Existing database/configuration | Do not overwrite/delete or use `-AllowExisting`. Review target and use upgrade procedure. |
| Environment/User Secrets conflict | Use a clean Windows account. Do not delete another project's secrets. |
| Port occupied | Stop only your own TRAMAVIREL process or ask for identification help. |
| JWT/MFA invalid | Preserve Windows account/private files; do not disable MFA. Explicit JWT rotation uses `ROTAR_JWT_LOCAL_SEGURO.ps1`, stopped APIs and confirmation; old tokens are invalidated and login may be needed. |
| 401/403/404/409/429 | Review authentication, permission, scope, conflict or throttling. Identity locks after five failed attempts for 15 minutes. |
| Build/migration fails | Stop, record first redacted error. Do not create new migrations or delete databases. |

Local HTTP, Windows Authentication with creation rights, trusted development SQL certificate and DPAPI are exclusive to this development setup. Application authentication, policies, endpoints and contracts are unchanged.

## 10. Fresh installation acceptance

From the root, before merge, run the installer tests without SQL or real data:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\TEST_LOCAL_SETUP.ps1
```

Actual acceptance requires seven downloads, version checks, builds, 34 migrations, Global creation, six health checks, login/MFA, graceful shutdown, restart after reboot, and initial Postman tests. Git and SSMS images are reference material, not evidence of running this candidate. Record real clean-PC screenshots without credentials, tokens, MFA keys or personal data. Windows/SQL Server execution is not available in the preparation environment.
