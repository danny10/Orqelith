# TRAMAVIREL — fresh Windows installation

[Español](SETUP.es.md) · [Home](../README.md)

This guide installs TRAMAVIREL on Windows x64 with a new SQL instance. For upgrades see [backup and recovery](BACKUP-RECOVERY.md).

## 0. Before starting

You need internet access, permission to install the programs, your own Windows account, a clean test computer and a phone for multifactor authentication. The repository is private: obtain authorized GitHub access or a source ZIP from the authorized repository.

Open **Windows PowerShell** from the Start menu, not Command Prompt. Apart from installers that request elevation, run the application under your normal Windows account. Do not change the global execution policy, user/system environment variables, firewall or other projects' settings. Copy each PowerShell block as a whole, paste it into the terminal and press Enter. Stop on errors.

## 1. Install the programs

These are reference versions. Setup requires Node.js 26.13.1 and accepts SDK 10.0.x. Use supported stable Postman and authenticator releases.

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

![Actual Git download page, visual reference, 2026-11-29](assets/install/git-windows.png)

### 1.2 .NET SDK

In the .NET download page, locate **SDK 10.0.404**, the Windows row, the Installers column and `x64`. Do not choose only ASP.NET Core Runtime or the compressed binary archives. Run the installer, choose Install, then Close. If you already have a newer compatible .NET 10 SDK patch, do not uninstall other SDKs; verify `dotnet --version` from the repository root.

### 1.3 SQL Server 2022 Express (required)

SQL Server stores data. SSMS is a separate graphical tool. Open the download link above, select a language, download and run the installer.

1. **Custom:** Run SQL2022-SSEI-Expr.exe and choose Custom. If prompted for English installation media, select English; it only changes setup language. Confirm the download directory, choose Install, then select Installation in SQL Server Installation Center.

2. **SQL Server Installation Center:** Choose the first link: New SQL Server standalone installation or add features to an existing installation. Do not select Reporting Services, Management Tools, Data Tools or Upgrade.

   ![SQL Server Installation Center](assets/install/01-centro-instalacion.jpg)

   *Installation Center: select the first link.*

3. **License Terms / Install Rules:** Accept the terms if you agree. Advance through Global Rules, Microsoft Update, Product Updates, Install Setup Files and Install Rules with Next. Resolve blocking errors; do not enable remote access or open firewall ports.

4. **Azure Extension for SQL Server:** Uncheck Azure Extension for SQL Server. Leave Azure Service Principal, Subscription ID, Resource Group, Region and Tenant ID empty. Click Next.

   ![Azure Extension for SQL Server](assets/install/02-extension-azure.jpg)

   *Azure extension: the photo shows the checkbox before clearing it.*

5. **Feature Selection:** Select only Database Engine Services. Uncheck SQL Server Replication, Machine Learning Services and Language Extensions, Full-Text and Semantic Extractions for Search, PolyBase Query Service for External Data and LocalDB. Keep default directories. Click Next.

   ![Feature Selection](assets/install/03-caracteristicas.jpg)

   *Features: the photo shows the initial selection; keep only Database Engine Services.*

6. **Instance Configuration:** Select Named instance and enter SQLEXPRESS; Instance ID should be SQLEXPRESS. Keep the default directory. If Installed instances already includes that instance, stop and use an isolated computer. Click Next.

   ![Instance Configuration](assets/install/04-instancia.jpg)

   *Named instance SQLEXPRESS.*

7. **Server Configuration:** In Service Accounts keep SQL Server Database Engine = Automatic and SQL Server Browser = Disabled. Do not change accounts or passwords. Leave Grant Perform Volume Maintenance Tasks privilege unchecked and keep default Collation. Click Next.

   ![Server Configuration](assets/install/05-servicios.jpg)

   *Services: Database Engine Automatic and SQL Server Browser Disabled.*

8. **Database Engine Configuration:** Select Windows authentication mode, not Mixed Mode. The sa password fields remain disabled. Verify your Windows account appears under Specify SQL Server administrators; if missing, choose Add Current User. Keep Data Directories, TempDB, Memory, User Instances and FILESTREAM defaults. Click Next.

   ![Database Engine Configuration](assets/install/06-autenticacion.jpg)

   *Windows authentication; the account name is hidden.*

9. **Installation Progress / Complete:** If Ready to Install appears, verify Express 2022, SQLEXPRESS and Database Engine Services, then choose Install. Check Complete / Succeeded. If setup closes and returns to the installation center, check the service below. Restart if requested.

Open Windows PowerShell from Start and run from any directory:

```powershell
Get-Service -Name 'MSSQL$SQLEXPRESS'
```

Expected: `Running` and `SQL Server (SQLEXPRESS)`. If stopped, start that service from Start → Services. If missing, check installation and instance name. Do not create databases manually. [Official Microsoft reference](https://learn.microsoft.com/en-us/sql/database-engine/install-windows/install-sql-server-from-the-installation-wizard-setup?view=sql-server-ver16).

### 1.4 SQL Server Management Studio 22 (recommended)

1. Open the SSMS link and choose Download SQL Server Management Studio 22 installer. Run `vs_SSMS.exe` (reference version 22.12.1).
2. **Visual Studio Installer** opens; it does not install the Visual Studio IDE. Under Workloads uncheck all options, including **Hybrid and migration** if selected. AI assistance, Business intelligence, Code tools and Database DevOps remain unchecked.

   ![SSMS 22 — Workloads](assets/install/07-ssms-cargas.jpg)

   *SSMS: clear Hybrid and migration, which is selected in the photo.*
3. Keep the automatically included SSMS core components and default location. Do not add individual components.
4. Choose Install while downloading and click **Install** at bottom right. Open SSMS from Start when finished. Restart if prompted.

Launch SSMS from Start. If necessary, choose Object Explorer → Connect → Database Engine. Set:

| Field | Value |
|---|---|
| Server type (if displayed) | Database Engine |
| Server name | `localhost\SQLEXPRESS` |
| Authentication | Windows Authentication |
| Database | Default (`master`) |
| Encryption | Mandatory |
| Trust Server Certificate | Only if needed for this self-signed local development connection |

![Official connection dialog screenshot (Microsoft Learn)](https://learn.microsoft.com/es-es/ssms/quickstarts/media/ssms-connect-query-sql-server/ssms-21-modern-connection-dialog-preview.png)

The screenshot shows SSMS 21 as a visual reference; the appearance can vary. See [official illustrated connection tutorial](https://learn.microsoft.com/es-es/ssms/quickstarts/ssms-connect-query-sql-server#conexión-a-una-instancia-de-sql-server).

Choose Connect. In SSMS, click New Query and select `master` in the database selector on `localhost\SQLEXPRESS`. Paste the following SQL and press F5 (do not run it in PowerShell):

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

## 2. Download TRAMAVIREL from GitHub

Open this guide in GitHub on the installation computer. Sign in with an authorized account. No files from another computer are required.

### 2.1 Download with Git (recommended)

Open Start → Windows PowerShell. Click the copy icon in the top-right corner of this GitHub code block, paste into PowerShell and press Enter. This creates TRAMAVIREL under your Windows home and downloads the branch corresponding to this guide.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location $HOME
    if (Test-Path -LiteralPath '.\TRAMAVIREL') {
        throw 'TRAMAVIREL already exists. Do not overwrite it.'
    }
    git clone --branch main --single-branch https://github.com/danny10/Orqelith.git TRAMAVIREL
    if ($LASTEXITCODE -ne 0) { throw 'Repository download failed.' }
    Set-Location -LiteralPath '.\TRAMAVIREL'
    git --no-pager log -1 --oneline
    if ($LASTEXITCODE -ne 0) { throw 'Could not verify the downloaded revision.' }
}
```

If Git prompts for authentication, sign in via your authorized GitHub account in the browser. Never put tokens in the URL. The final line shows the commit identifier and message. The historical URL is a technical identifier.

### 2.2 Alternative: GitHub ZIP

In the [repository for this version](https://github.com/danny10/Orqelith/tree/main), select **Code → Download ZIP**. Right-click the ZIP → Extract All. Move or rename the extracted folder to `TRAMAVIREL` under your home; never overwrite existing copies. The root contains `Orqelith.sln`, `scripts`, `frontend` and `docs`.

### 2.3 Verify the directory

Open Start → Windows PowerShell as your normal Windows user. Copy and paste the entire block:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    Get-Location
    Test-Path .\Orqelith.sln
    Test-Path .\scripts\SETUP_WINDOWS.ps1
}
```

The location must end in `TRAMAVIREL` under your Windows home. Both final lines must return `True`. If you see an error or `False`, stop and review the download or extraction in section 2. Subsequent command blocks enter that directory automatically, even in a new terminal.

## 3. Command 1 — install and configure

Open Windows PowerShell from Start as your normal Windows user. With SQL Server running and no conflicting environment variables, copy and paste the entire block. It automatically enters `$HOME\TRAMAVIREL` and checks the solution and script before execution:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'TRAMAVIREL project root not found. Check section 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\SETUP_WINDOWS.ps1' -PathType Leaf)) {
        throw 'Script not found. Check the download.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer 'localhost\SQLEXPRESS'
    if ($LASTEXITCODE -ne 0) { throw 'Command did not complete successfully.' }
}
```

Execution-policy bypass applies only to the invoked PowerShell process, not global policy. For the default SQL instance use `-SqlServer 'localhost'`. Do not use `-AllowExisting` or `01_PrepararBases.ps1` for fresh installation. The script checks targets before restoring/building, restores local dependencies, builds .NET Release and Angular, generates a random Windows DPAPI-protected JWT key, prepares private configuration and applies existing migrations. There is no SQL password to enter. Do not use the development SQL administrator account in production.

| Environment variable (API/EF process only) | New database | Expected migrations |
|---|---|---:|
| `TRAMAVIREL_AUTH_DB_CONNECTION_STRING` | `TramavirelAuthDb` | 20 |
| `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING` | `TramavirelClientesDb` | 8 |
| `TRAMAVIREL_COBROS_DB_CONNECTION_STRING` | `TramavirelCobrosDb` | 10 |
| Total | | 38 |

**No manual environment setup is needed.** The following exact examples are only for a technician performing manual EF work in a separate verified terminal, not before the assistant or startup. Close that terminal when finished. EF design-time factories do not read the private JSON files and can fall back to a historical target if variables are omitted.

```powershell
$env:TRAMAVIREL_AUTH_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelAuthDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelClientesDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:TRAMAVIREL_COBROS_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelCobrosDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
foreach ($name in 'TRAMAVIREL_AUTH_DB_CONNECTION_STRING','TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING','TRAMAVIREL_COBROS_DB_CONNECTION_STRING') {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new([Environment]::GetEnvironmentVariable($name,'Process'))
    Write-Host "$name -> $($builder['Data Source']) / $($builder['Initial Catalog'])"
}
```

For a default instance replace `localhost\SQLEXPRESS` with `localhost` in all three strings. Do not set user/system variables or a common `ConnectionStrings__DefaultConnection`. `TrustServerCertificate=True` is for this local development connection only, never production.

The setup script checks counts 20, 8 and 10 and prints `TRAMAVIREL setup complete` only on success. In SSMS, connected to the same SQL instance used by setup, refresh Databases. Open New Query, select `master`, paste the following SQL and press F5:

```sql
SELECT N'Auth' AS Service, COUNT(*) AS Migrations FROM TramavirelAuthDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Clientes', COUNT(*) FROM TramavirelClientesDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Cobros', COUNT(*) FROM TramavirelCobrosDb.dbo.__EFMigrationsHistory;
```

Expected: `Auth 20`, `Clientes 8`, `Cobros 10`. Verify migration IDs in each `__EFMigrationsHistory`: latest Auth `20261201100000_DurablePasswordRecovery`, Clientes `20261201110000_CanonicalDocumentIdentity`, Cobros `20261130230000_FinancialIntegrityConstraints`. Do not create new migrations or tables manually. A failure can leave partial private files/databases; do not delete or retry blindly. Preserve a redacted error and request review.

**Private configuration:** each `appsettings.Development.json` contains the database connection and is ignored by Git. `secrets.tramavirel.json` (root, excluded from Git and Docker) stores the DPAPI-encrypted JWT key, which is decrypted only in the local API process setup. Do not transfer this file to another Windows account/computer. The unique MFA directory lives under `%LOCALAPPDATA%\TRAMAVIREL`; do not delete or share it. Existing databases, JWT identifiers and namespaces are unchanged. If another installation's User Secrets or overriding environment variables are detected, stop and use a clean Windows account; do not delete them.

## 4. Command 2 — create the Global Administrator

After command 1 completes successfully and all three databases are verified in SSMS, keep Auth stopped. Open Windows PowerShell from Start or use the same terminal. Copy and paste the entire block; it automatically enters `$HOME\TRAMAVIREL`. Do not run this command if a Global Administrator already exists:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'TRAMAVIREL project root not found. Check section 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1' -PathType Leaf)) {
        throw 'Script not found. Check the download.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
    if ($LASTEXITCODE -eq 2) { Write-Host 'Administrator was not created. Review the message above.' -ForegroundColor Yellow }
    elseif ($LASTEXITCODE -ne 0) { throw 'Command did not complete successfully.' }
}
```

At the email prompt enter your own email, or `admin@tramavirel.test` only for a fictional local test account without email delivery. Press Enter. The script displays the password requirements: at least 12 characters and 4 distinct characters, an uppercase (A-Z) and lowercase (a-z) letter, a digit (0-9), and a non-alphanumeric character (for example `!` or `#`). Enter a new unique password; input is hidden. Press Enter and confirm when prompted. If a requirement fails or the confirmation does not match, the script explains what to correct and prompts again without starting the backend. If the service rejects the locally validated input, stop and retain only the message, without credentials. There is no default password. Store it in a secure password manager.

The offline bootstrap creates one active, confirmed user, assigns `AdministradorGlobal`, records the audit and rejects creation of a second Global through this route. Expected message: `Administrador Global creado. Active MFA antes de administrar organizaciones.` Do not insert users through SQL or repeat the bootstrap when a Global exists. Your Windows SQL login and the TRAMAVIREL Global Administrator are different accounts.

## 5. Command 3 — start everything

After creating the Global Administrator, open a new Windows PowerShell window from Start as your normal Windows user. Copy and paste the entire block; no manual directory change is required:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'TRAMAVIREL project root not found. Check section 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\INICIAR_LOCAL.ps1' -PathType Leaf)) {
        throw 'Script not found. Check the download.'
    }
    if (Get-NetTCPConnection -LocalPort 4200 -State Listen -ErrorAction SilentlyContinue) {
        throw 'Port 4200 is already in use. Stop only your own frontend.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
    if ($LASTEXITCODE -ne 0) { throw 'Command did not complete successfully.' }
    $frontend = Join-Path (Get-Location).Path 'frontend'
    Start-Process -FilePath 'cmd.exe' -WorkingDirectory $frontend -ArgumentList '/k', 'title TRAMAVIREL - Angular && npm.cmd start'
}
```

The launcher builds all three APIs sequentially before opening terminals. If a build fails, applications do not start. After successful builds, the launcher opens three terminals (Auth, Clientes and Cobros). The additional command opens Angular in a fourth terminal. Leave them open. Wait for each API's listening message and Angular's local URL. Stop if any fails. The launcher checks occupied ports and does not terminate unrelated processes. No JWT is printed or provided to Angular.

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

1. Enter the email/password you created. If the Global Administrator has not verified MFA, **Protege tu cuenta** (Protect your account) opens automatically. Organizations and other modules remain unavailable until MFA is completed; refreshing or changing the URL does not remove the requirement. You can sign out and continue later.
2. Confirm your password and click **Configurar autenticador**. A TOTP key appears; never share or screenshot it. If you refresh before activation, confirm your password again to obtain the key.
3. In the phone authenticator, add an Other/TOTP account manually using that key. If manual key entry is not available, use another compatible TOTP app. Keep automatic phone time enabled.
4. Enter the current six-digit code and click **Activar MFA**. Earlier sessions close; log in again with email, password and current code. Global MFA must remain enabled.
5. Check the dashboard and organizations. Fresh databases contain no existing business data; use fictional test records. Email recovery is disabled for this route.

Alternatively activate MFA using Postman requests 01.01–01.04 in the [testing guide](../postman/TESTING-GUIDE.md). If MFA is already active, **do not repeat 01.02/01.03**; start at 01.04. Never share screenshots of tokens, passwords or MFA secrets.

## 7. Postman verification

In Postman Desktop, Import both files under `postman` inside `TRAMAVIREL` in your Windows home: `Orqelith.postman_collection.json` and `Orqelith.postman_environment.example.json`. Select the imported environment. Set local `adminEmail`, `adminPassword`, `adminCodigoMfa` (current code, not TOTP secret), `authUrl=http://localhost:5101`, `clientesUrl=http://localhost:5102`, `cobrosUrl=http://localhost:5103`. Do not sync or export credentials/tokens.

Run 00.04–00.06, then 01.04 if MFA is enabled, then 01.08 (expected status codes in the index). If MFA is not active, follow 01.01–01.04. Before any request set `confirmarValidacion=BD_AISLADA_VERIFICADA` only after verifying all three actual targets. That variable is not an automatic SQL destination check. Follow the [Postman guide and request index](../postman/TESTING-GUIDE.md). Do not run the global Runner or blindly retry financial writes.

## 8. Daily use: stop and restart

Sign out in the browser. Press `Ctrl+C` in each of the four TRAMAVIREL terminals; confirm if npm asks whether to terminate the job. When the prompt returns, type `exit`. Do not use `taskkill /IM dotnet.exe` or kill all Node processes. SQL Server remains a Windows service; you can shut down normally.

To start again, open Windows PowerShell from Start and copy the entire block. The initial terminal directory does not matter:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'TRAMAVIREL project root not found. Check section 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\INICIAR_LOCAL.ps1' -PathType Leaf)) {
        throw 'Script not found. Check the download.'
    }
    if (Get-NetTCPConnection -LocalPort 4200 -State Listen -ErrorAction SilentlyContinue) {
        throw 'Port 4200 is already in use. Stop only your own frontend.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
    if ($LASTEXITCODE -ne 0) { throw 'Command did not complete successfully.' }
    $frontend = Join-Path (Get-Location).Path 'frontend'
    Start-Process -FilePath 'cmd.exe' -WorkingDirectory $frontend -ArgumentList '/k', 'title TRAMAVIREL - Angular && npm.cmd start'
}
```

Open `http://localhost:4200`. Do not rerun commands 1 and 2, reinstall dependencies or regenerate JWT keys. After an authorized code update, use the upgrade/dependency procedure before starting. Historical databases `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb` **are not renamed or migrated automatically**; scripts naming those databases are not instructions for a fresh installation.

## 9. Troubleshooting and security

| Issue | Action |
|---|---|
| `-File` error / `.ps1` file not found | Copy the entire block from the relevant section: it includes the directory change and script check. If the path fails, review section 2. Do not rerun setup. |
| Missing SDK/Node | Install indicated version and open a new terminal. |
| SQL connection fails | Verify `MSSQL$SQLEXPRESS`, instance, Windows user and permissions. Do not enable remote access. |
| `DataSource` error | Candidate uses canonical `SqlConnectionStringBuilder` keys; verify candidate version and record any error. |
| Existing database/configuration | Do not overwrite/delete or use `-AllowExisting`. Review target and use upgrade procedure. |
| Environment/User Secrets conflict | Use a clean Windows account. Do not delete private configuration belonging to other applications. |
| Port occupied | Stop only your own TRAMAVIREL process or ask for identification help. |
| JWT/MFA invalid | Preserve Windows account/private files; do not disable MFA. Explicit JWT rotation uses `ROTAR_JWT_LOCAL_SEGURO.ps1`, stopped APIs and confirmation; old tokens are invalidated and login may be needed. |
| 401/403/404/409/429 | Review authentication, permission, scope, conflict or throttling. Identity locks after five failed attempts for 15 minutes. |
| `CS2012` / locked DLL | Stop only TRAMAVIREL terminals with Ctrl+C. The launcher builds APIs sequentially and starts them without rebuilding. If the error persists, identify which process holds the file; do not disable antivirus or delete databases. |
| Build/migration fails | Stop, record first redacted error. Do not create new migrations or delete databases. |
| `/swagger` missing | Ensure `Development` environment and ports `5101/5102/5103`. |
| `401` although Postman contains a token | Token may be expired or revoked; rerun login/context. Stored value does not guarantee a valid session. |
| `403` for administrator | Check role, permissions, `org_id` and applicable MFA requirements (absolute session max 8 hours). Global Administrator must complete MFA before administration. |
| `404` for another tenant's customer | This may be the **expected** tenant isolation response. |
| `409` for idempotency/overpayment | Often an **expected** negative test; inspect Postman Test Results. |
| Email unavailable | Real email delivery is not configured in the fresh local setup; use authorized administrative provisioning, never invent identity tokens in SQL. |
| Reset password revokes token | Sign in again with updated credentials. |
| Docker resource concerns | Docker is optional; SQL Server + `dotnet run` do not require WSL 2. |
| Session revocation returns `204` without visible effect | `DELETE /api/auth/sessions/{sid}` limits the operation to owned sessions. With a valid JWT and non-empty GUID, it returns `204` even if no revocable session matches. Check the identifier with `POST /api/auth/sessions` using another valid session of the same account and verify that the revoked JWT returns `401` from `GET /api/auth/session/validate`. |

Local HTTP, Windows Authentication with creation rights, trusted development SQL certificate and DPAPI are exclusive to this development setup. Application authentication, policies, endpoints and contracts are unchanged.


If Angular returns `Cannot POST /auth-api/api/auth/login`, start it from `frontend` with `npm.cmd start` (the script loads `proxy.conf.json`). Do not use `ng serve` without the proxy. An Auth 401 is a different response; check session, credentials and context without disabling MFA.

## 10. Final verification

Open Windows PowerShell from Start and copy the entire block to check setup without changing databases:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'TRAMAVIREL project root not found. Check section 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\TEST_LOCAL_SETUP.ps1' -PathType Leaf)) {
        throw 'Script not found. Check the download.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\TEST_LOCAL_SETUP.ps1
    if ($LASTEXITCODE -ne 0) { throw 'Command did not complete successfully.' }
}
```

Verify 38 migrations, six health endpoints returning HTTP 200, Global sign-in with MFA, initial Postman requests and restart without repeating setup. See [testing](TESTING.md). Never share credentials or screenshots of secrets.
