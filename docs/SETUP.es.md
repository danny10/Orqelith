# TRAMAVIREL — instalación desde cero en Windows

[English](SETUP.md) · [Inicio](../README.es.md)

Esta guía instala TRAMAVIREL en Windows x64 con una instancia SQL nueva. Para actualizar una instalación existente, consulta [respaldo y recuperación](BACKUP-RECOVERY.es.md).

## 0. Antes de comenzar

Esta guía es para instalar la aplicación en un PC de pruebas nuevo, sin conocimientos de programación. Necesitas conexión a Internet, permisos para instalar los programas, una cuenta Windows propia y un teléfono para el segundo factor. El repositorio es privado: necesitas autorización para acceder por GitHub o una descarga ZIP del repositorio autorizado.

Elige **Windows PowerShell** (abre Inicio, escribe `Windows PowerShell`, pulsa Enter). No es el símbolo del sistema (CMD). Salvo los instaladores de programas que soliciten permisos, utiliza tu cuenta normal; no ejecutes la aplicación como administrador de Windows. No cambies la política de ejecución global, variables de usuario/sistema, firewall ni configuraciones de otros proyectos. Cada bloque de PowerShell se puede copiar entero y pegar en la terminal; pulsa Enter y espera a que regrese el cursor. Si aparece un error, detente.

## 1. Instalar los programas

Las versiones son las de referencia. El instalador requiere Node.js 26.13.1 y acepta SDK 10.0.x. Usa versiones estables compatibles de Postman y Authenticator.

| Programa | Versión / requisito | Descarga oficial |
|---|---|---|
| Git | 2.56.1 x64, solo necesario si descargas por GitHub | [Git for Windows](https://git-scm.com/install/windows) |
| .NET SDK | 10.0.404 x64; SDK 10 LTS, no solo Runtime | [.NET 10](https://dotnet.microsoft.com/es-es/download/dotnet/10.0) |
| SQL Server | 2022 Express, motor de base de datos | [SQL Server 2022 Express](https://www.microsoft.com/es-mx/download/details.aspx?id=108838) |
| SSMS | 22, recomendado para verificar las bases | [SQL Server Management Studio](https://learn.microsoft.com/es-es/ssms/install/install) |
| Node.js | 26.13.1 x64; incluye npm 11.20.0 | [Node.js 26.13.1](https://nodejs.org/es/download/archive/v26.13.1) |
| Postman Desktop | Estable x64, para pruebas de API | [Postman](https://www.postman.com/downloads/) |
| Microsoft Authenticator | Estable en Android/iOS, o equivalente TOTP | [Microsoft Authenticator](https://support.microsoft.com/es-es/authenticator/download-microsoft-authenticator) |

Visual Studio y Visual Studio Code son editores de código opcionales; **no los necesitas**. El SDK es el conjunto de herramientas para compilar y ejecutar el backend. Angular CLI, Angular Material 22.3.0, TypeScript y Vitest 4.1.12 se restauran con `npm ci` desde el lockfile. ASP.NET Core/EF Core 10.0.15 y dotnet-ef 10.0.15 están definidos por el proyecto. No instales Angular CLI o EF globalmente. No se necesita Docker, WSL, SMTP ni Mailpit.

### 1.1 Git (opcional para ZIP)

En la página de Git selecciona **Git for Windows/x64 Setup**, no Portable ni ARM64. Abre el `.exe` descargado, acepta los términos y conserva las opciones predeterminadas; si aparece la opción de PATH, selecciona Git from the command line and also from 3rd-party software. Finaliza. No hace falta configurar un nombre de autor de Git para clonar y probar.

![Página real de Git, referencia del 29/11/2026](assets/install/git-windows.png)

### 1.2 .NET SDK

Abre el enlace de .NET, busca la columna **Compilación de aplicaciones: SDK**, SDK 10.0.404; fila Windows, columna **Instaladores**, `x64`. No descargues exclusivamente ASP.NET Core Runtime ni archivos binarios comprimidos. Ejecuta el instalador, pulsa Install y Close cuando finalice. Si ya tienes SDK 10 con un parche más reciente compatible, no desinstales otro SDK: verifica `dotnet --version` desde la raíz.

### 1.3 SQL Server 2022 Express (obligatorio)

SQL Server almacena los datos. SSMS es una herramienta gráfica independiente. Abre el enlace de SQL Server 2022 Express de la tabla, elige Español o English, descarga y ejecuta el instalador.

1. **Custom:** Ejecuta SQL2022-SSEI-Expr.exe y selecciona Personalizada (Custom). Si solicita idioma de instalación en inglés (English), selecciónalo; solo cambia el idioma del asistente. Confirma la carpeta de descarga de medios y pulsa Install. Cuando aparezca SQL Server Installation Center, selecciona Installation a la izquierda.

2. **SQL Server Installation Center:** Pulsa el primer enlace: New SQL Server standalone installation or add features to an existing installation. No elijas Reporting Services, Management Tools, Data Tools ni Upgrade.

   ![SQL Server Installation Center](assets/install/01-centro-instalacion.jpg)

   *Centro de instalación: selecciona el primer enlace.*

3. **License Terms / Install Rules:** Acepta los términos si estás de acuerdo. Avanza con Next por Global Rules, Microsoft Update, Product Updates, Install Setup Files e Install Rules. Resuelve errores bloqueantes. No habilites acceso remoto ni abras puertos de firewall para esta instalación local.

4. **Azure Extension for SQL Server:** Desmarca la casilla Azure Extension for SQL Server. No rellenes Azure Service Principal, Subscription ID, Resource Group, Region o Tenant ID. Pulsa Next.

   ![Azure Extension for SQL Server](assets/install/02-extension-azure.jpg)

   *Extensión de Azure: la fotografía muestra la casilla antes de desmarcarla.*

5. **Feature Selection:** Marca únicamente Database Engine Services. Desmarca SQL Server Replication, Machine Learning Services and Language Extensions, Full-Text and Semantic Extractions for Search, PolyBase Query Service for External Data y LocalDB. Conserva los directorios. Pulsa Next.

   ![Feature Selection](assets/install/03-caracteristicas.jpg)

   *Características: la fotografía muestra la selección inicial; deja únicamente Database Engine Services.*

6. **Instance Configuration:** Selecciona Named instance. Escribe SQLEXPRESS; Instance ID debe mostrar SQLEXPRESS. No cambies el directorio. Si Installed instances ya contiene esa instancia, detente y usa un equipo aislado. Pulsa Next.

   ![Instance Configuration](assets/install/04-instancia.jpg)

   *Instancia con nombre SQLEXPRESS.*

7. **Server Configuration:** En Service Accounts deja SQL Server Database Engine = Automatic y SQL Server Browser = Disabled. No cambies cuentas ni contraseñas. Deja desmarcada Grant Perform Volume Maintenance Tasks privilege y conserva Collation predeterminada. Pulsa Next.

   ![Server Configuration](assets/install/05-servicios.jpg)

   *Servicios: Database Engine en Automatic y SQL Server Browser en Disabled.*

8. **Database Engine Configuration:** Selecciona Windows authentication mode (no Mixed Mode). La contraseña de sa queda deshabilitada. Comprueba que tu usuario aparece en Specify SQL Server administrators; si falta, pulsa Add Current User. Conserva Data Directories, TempDB, Memory, User Instances y FILESTREAM predeterminados. Pulsa Next.

   ![Database Engine Configuration](assets/install/06-autenticacion.jpg)

   *Autenticación de Windows; se ha ocultado el nombre del usuario.*

9. **Installation Progress / Complete:** Si aparece Ready to Install, revisa Express 2022, SQLEXPRESS y Database Engine Services, y pulsa Install. Verifica Complete / Succeeded. Si el asistente se cierra y vuelve al centro, comprueba el servicio indicado abajo. Reinicia si lo solicita.

Abre Windows PowerShell desde Inicio y ejecuta desde cualquier carpeta:

```powershell
Get-Service -Name 'MSSQL$SQLEXPRESS'
```

Debe aparecer `Running` y `SQL Server (SQLEXPRESS)`. Si aparece `Stopped`, inicia ese servicio desde Inicio → Servicios. Si no existe, revisa la instalación y el nombre de instancia. No crees bases manualmente. [Referencia oficial de Microsoft](https://learn.microsoft.com/es-es/sql/database-engine/install-windows/install-sql-server-from-the-installation-wizard-setup?view=sql-server-ver16).

### 1.4 SSMS 22 (recomendado)

1. Abre el enlace de SSMS y pulsa **Descargar el instalador de SQL Server Management Studio 22**. Ejecuta `vs_SSMS.exe` (versión de referencia 22.12.1).
2. Se abrirá **Visual Studio Installer**; no instala Visual Studio IDE. En Cargas de trabajo desmarca todas las opciones, incluida **Híbrido y migración** si está seleccionada. Asistencia de IA, Inteligencia empresarial, Herramientas de código y DevOps de base de datos deben quedar desmarcadas.

   ![SSMS 22 — Workloads](assets/install/07-ssms-cargas.jpg)

   *SSMS: desmarca Híbrido y migración, que aparece seleccionado en la fotografía.*
3. Conserva Componentes principales de SSMS, incluidos automáticamente. No añadas componentes individuales. Mantén la ubicación predeterminada.
4. Elige Instalar durante la descarga y pulsa **Instalar** abajo a la derecha. Abre SSMS desde Inicio cuando termine. Reinicia si se solicita.

Abre SQL Server Management Studio desde Inicio. Si no se abre la ventana de conexión, elige Explorador de objetos → Conectar → Motor de base de datos. Introduce:

| Campo | Valor |
|---|---|
| Tipo (si aparece) | Motor de base de datos / Database Engine |
| Servidor | `localhost\SQLEXPRESS` |
| Autenticación | Windows Authentication |
| Base | Predeterminada (`master`) |
| Cifrado | Obligatorio / Mandatory |
| Confiar en el certificado del servidor | Marcar solo para esta conexión de desarrollo local con certificado autofirmado, si es necesario |

![Captura oficial de la ventana de conexión de SSMS (referencia visual, Microsoft Learn)](https://learn.microsoft.com/es-es/ssms/quickstarts/media/ssms-connect-query-sql-server/ssms-21-modern-connection-dialog-preview.png)

La captura usa SSMS 21; los campos descritos también están documentados para la interfaz moderna, y su apariencia puede variar. [Tutorial oficial con más capturas](https://learn.microsoft.com/es-es/ssms/quickstarts/ssms-connect-query-sql-server#conexión-a-una-instancia-de-sql-server).

Pulsa Conectar. En SSMS, selecciona Nueva consulta; en el selector de base de datos de la barra superior elige `master` en `localhost\SQLEXPRESS`. Copia este código y pulsa F5 (no lo ejecutes en PowerShell):

```sql
SELECT @@SERVERNAME AS ServerName,
       SERVERPROPERTY('ProductVersion') AS ProductVersion,
       SERVERPROPERTY('Edition') AS Edition;
SELECT name FROM sys.databases
WHERE name IN (N'TramavirelAuthDb', N'TramavirelClientesDb', N'TramavirelCobrosDb',
               N'OrqelithAuthDb', N'OrqelithClientesDb', N'OrqelithCobrosDb');
```

La versión de SQL Server 2022 empieza por `16.`; la edición debe ser Express. La segunda consulta debe devolver **cero filas**, incluidas las denominaciones históricas. Si devuelve alguna, detente: no borres bases. El instalador creará las tres automáticamente. Una instancia predeterminada de SQL Server 2022 Developer también sirve para desarrollo; utiliza `localhost` en lugar de `localhost\SQLEXPRESS` y cambia el parámetro del comando 1, pero la ruta principal de esta guía es Express.

### 1.5 Node.js y npm

En la página del archivo de Node.js, desplázate hasta **Installer Packages**, selecciona `node-v26.13.1-x64.msi` (no el ZIP de Binary Downloads). Ejecuta el MSI, acepta la licencia y conserva Node.js runtime, npm package manager y Add to PATH. No marques instalación automática de herramientas adicionales (Python, Chocolatey, Build Tools) para módulos nativos. Pulsa Install y Finish.

### 1.6 Postman y autenticador

En Postman busca **The Postman app → Windows x64**, no Postman CLI ni plugins. Ejecuta el instalador de escritorio. No exportes colecciones/entornos con contraseñas ni sincronices secretos. En el teléfono abre el enlace de Microsoft Authenticator y elige Android o iOS; instala desde su tienda oficial. No agregues una cuenta TOTP hasta el paso 6. Puedes usar otro autenticador compatible con TOTP.

### 1.7 Verificar programas

Cierra las terminales viejas y abre una nueva ventana de Windows PowerShell para que cargue el PATH actualizado. Desde cualquier carpeta:

```powershell
dotnet --version
node --version
npm.cmd --version
```

Resultados de referencia: `10.0.404` (SDK 10.0.x), `v26.13.1`, `11.20.0`. Si utilizas Git, ejecuta además `git --version` (referencia `git version 2.56.1.windows.1`; el sufijo puede variar). Si no se reconoce un comando, verifica la instalación y abre una terminal nueva. No instales otra versión automáticamente ni modifiques PATH global a mano.

## 2. Obtener TRAMAVIREL desde GitHub

Abre esta guía en GitHub desde el computador donde instalarás la aplicación. Inicia sesión con una cuenta autorizada. No necesitas archivos de otro equipo.

### 2.1 Descargar con Git (recomendado)

Abre Inicio → Windows PowerShell. Pulsa el icono de copiar del bloque de GitHub (esquina superior derecha), pega con clic derecho o Ctrl+V en PowerShell y pulsa Enter. El comando crea la carpeta TRAMAVIREL en tu usuario de Windows y descarga la rama correspondiente a esta guía.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location $HOME
    if (Test-Path -LiteralPath '.\TRAMAVIREL') {
        throw 'La carpeta TRAMAVIREL ya existe. No sobrescribir.'
    }
    git clone --branch main --single-branch https://github.com/danny10/Orqelith.git TRAMAVIREL
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo descargar TRAMAVIREL.' }
    Set-Location -LiteralPath '.\TRAMAVIREL'
    git --no-pager log -1 --oneline
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo verificar la version descargada.' }
}
```

Si Git solicita autenticación, inicia sesión en el navegador con tu cuenta GitHub autorizada. No escribas tokens en la URL. Al finalizar verás el identificador del commit y su mensaje. El nombre histórico de la URL es técnico.

### 2.2 Alternativa: ZIP de GitHub

En el [repositorio de esta versión](https://github.com/danny10/Orqelith/tree/main), pulsa **Code → Download ZIP**. Clic derecho sobre el ZIP → Extraer todo. Mueve o renombra la carpeta extraída a `TRAMAVIREL` dentro de tu carpeta de usuario; no sobrescribas una existente. La raíz debe contener `Orqelith.sln`, `scripts`, `frontend` y `docs`.

### 2.3 Verificar la carpeta

Abre Inicio → Windows PowerShell (no necesitas permisos de administrador). Copia y pega el bloque completo:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    Get-Location
    Test-Path .\Orqelith.sln
    Test-Path .\scripts\SETUP_WINDOWS.ps1
}
```

La ruta debe terminar en `TRAMAVIREL` dentro de tu carpeta de usuario. Las dos últimas líneas deben devolver `True`. Si aparece un error o `False`, detente y revisa la extracción o descarga de la sección 2. Los bloques siguientes entran automáticamente en esa carpeta, incluso si abres una terminal nueva.

## 3. Comando 1 — instalar y configurar

Abre Windows PowerShell desde Inicio con tu usuario normal. Con SQL Server iniciado y sin variables de otra instalación, copia y pega el bloque completo. Este entra automáticamente en la carpeta `$HOME\TRAMAVIREL` y comprueba que existen la solución y el script antes de ejecutarlo:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'No se encontro la raiz del proyecto TRAMAVIREL. Revisa la seccion 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\SETUP_WINDOWS.ps1' -PathType Leaf)) {
        throw 'No se encontro el script. Revisa la descarga.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer 'localhost\SQLEXPRESS'
    if ($LASTEXITCODE -ne 0) { throw 'El comando no finalizo correctamente.' }
}
```

El permiso de ejecución se limita al proceso PowerShell invocado, no cambia la política global. Si tu instancia es la predeterminada usa `-SqlServer 'localhost'`. No uses `-AllowExisting` ni `01_PrepararBases.ps1` para una instalación nueva. El script verifica los destinos antes de restaurar/compilar, instala dependencias locales, compila .NET Release y Angular, genera una clave JWT aleatoria protegida con DPAPI de Windows, prepara las configuraciones privadas y aplica las migraciones ya existentes. No se necesita escribir claves ni contraseñas SQL. No uses la cuenta de Windows administradora de SQL para producción.

| Variable de entorno (solo proceso de cada API o EF) | Base de datos nueva | Migraciones esperadas |
|---|---|---:|
| `TRAMAVIREL_AUTH_DB_CONNECTION_STRING` | `TramavirelAuthDb` | 20 |
| `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING` | `TramavirelClientesDb` | 8 |
| `TRAMAVIREL_COBROS_DB_CONNECTION_STRING` | `TramavirelCobrosDb` | 10 |
| Total | | 38 |

**No tienes que ejecutar las variables manualmente.** Se generan automáticamente con autenticación de Windows. El siguiente bloque es la referencia exacta lista para copiar únicamente si un técnico necesita usar EF manualmente en una consola separada de esta instalación, después de verificar el destino. No lo ejecutes antes del asistente ni dejes esa consola abierta para arrancar: el lanzador nuevo rechaza overrides ajenos. Las factories de EF no leen los JSON privados y pueden usar un destino histórico si faltan estas variables.

```powershell
$env:TRAMAVIREL_AUTH_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelAuthDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelClientesDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:TRAMAVIREL_COBROS_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelCobrosDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
foreach ($name in 'TRAMAVIREL_AUTH_DB_CONNECTION_STRING','TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING','TRAMAVIREL_COBROS_DB_CONNECTION_STRING') {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new([Environment]::GetEnvironmentVariable($name,'Process'))
    Write-Host "$name -> $($builder['Data Source']) / $($builder['Initial Catalog'])"
}
```

Para instancia predeterminada cambia `localhost\SQLEXPRESS` por `localhost` en las tres líneas. No configures variables de usuario/sistema ni `ConnectionStrings__DefaultConnection` común. Cierra esta consola al terminar. `TrustServerCertificate=True` se limita a esta conexión local de desarrollo; no usar en producción.

El instalador espera 20, 8 y 10 migraciones, y muestra `TRAMAVIREL setup complete` solo después de finalizar. En SSMS, conectado a la misma instancia SQL utilizada por el instalador, actualiza Bases de datos. Abre Nueva consulta, selecciona `master` y copia este código; pulsa F5:

```sql
SELECT N'Auth' AS Service, COUNT(*) AS Migrations FROM TramavirelAuthDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Clientes', COUNT(*) FROM TramavirelClientesDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Cobros', COUNT(*) FROM TramavirelCobrosDb.dbo.__EFMigrationsHistory;
```

Resultado esperado: `Auth 20`, `Clientes 8`, `Cobros 10`. Comprueba los identificadores en cada `__EFMigrationsHistory`: últimas migraciones Auth `20261201100000_DurablePasswordRecovery`, Clientes `20261201110000_CanonicalDocumentIdentity`, Cobros `20261130230000_FinancialIntegrityConstraints`. No crees una migración inicial ni tablas a mano. Si falla la instalación, puede haber archivos privados o bases parciales; no borres ni repitas a ciegas. Conserva el error sin información sensible y solicita revisión.

**Configuración privada:** los tres `appsettings.Development.json` contienen las conexiones y no se versionan; `secrets.tramavirel.json` (en la raíz, excluido de Git y Docker) almacena únicamente la clave JWT cifrada mediante DPAPI, que se descifra en el proceso local de cada API. No copies ese archivo a otro usuario/equipo. El directorio MFA es único bajo `%LOCALAPPDATA%\TRAMAVIREL`; no lo borres ni lo compartas. Los identificadores JWT, namespaces y bases preexistentes se conservan. No mezcles User Secrets de otra instalación. Si el asistente detecta variables o User Secrets de otra copia, detente y usa una cuenta Windows limpia; no los borres.

## 4. Comando 2 — crear el Administrador Global

Después de que el comando 1 termine correctamente y hayas verificado las tres bases en SSMS, deja la API Auth detenida. Abre Windows PowerShell desde Inicio (o utiliza la misma terminal). Copia y pega el bloque completo; se ubicará automáticamente en `$HOME\TRAMAVIREL`. No ejecutes este comando si ya existe un Administrador Global:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'No se encontro la raiz del proyecto TRAMAVIREL. Revisa la seccion 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1' -PathType Leaf)) {
        throw 'No se encontro el script. Revisa la descarga.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
    if ($LASTEXITCODE -eq 2) { Write-Host 'No se creo el administrador. Revisa el mensaje anterior.' -ForegroundColor Yellow }
    elseif ($LASTEXITCODE -ne 0) { throw 'El comando no finalizo correctamente.' }
}
```

Cuando pregunte correo, escribe uno propio o, exclusivamente para una prueba local sin correo real, `admin@tramavirel.test`. Pulsa Enter. El script muestra los requisitos de contraseña: al menos 12 caracteres y 4 diferentes, una mayúscula (A-Z), una minúscula (a-z), un número (0-9) y un carácter no alfanumérico (por ejemplo `!` o `#`). Escribe una contraseña nueva y única; la entrada está oculta. Pulsa Enter y repítela cuando se solicite. Si no cumple los requisitos o no coincide, el script te indica qué corregir y vuelve a pedirla sin iniciar el backend. Si aparece un rechazo del servicio después de la validación local, detente y conserva solo el mensaje sin credenciales. No existe una contraseña predeterminada. Guarda tu contraseña en un gestor seguro.

El comando offline crea un Global activo con correo confirmado, asigna `AdministradorGlobal`, registra la auditoría y se niega a crear otro por esta vía. Resultado esperado: `Administrador Global creado. Active MFA antes de administrar organizaciones.` No inyectes credenciales en SQL ni repitas el comando si ya existe un Global. La cuenta SQL de Windows y el Administrador Global de TRAMAVIREL son cuentas diferentes.

## 5. Comando 3 — iniciar todo

Después de crear el Administrador Global, abre una nueva ventana de Windows PowerShell desde Inicio con tu usuario normal. Copia y pega el bloque completo; no necesitas entrar manualmente en la carpeta:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'No se encontro la raiz del proyecto TRAMAVIREL. Revisa la seccion 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\INICIAR_LOCAL.ps1' -PathType Leaf)) {
        throw 'No se encontro el script. Revisa la descarga.'
    }
    if (Get-NetTCPConnection -LocalPort 4200 -State Listen -ErrorAction SilentlyContinue) {
        throw 'Puerto 4200 ocupado. Deten solo tu propio frontend.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
    if ($LASTEXITCODE -ne 0) { throw 'El comando no finalizo correctamente.' }
    $frontend = Join-Path (Get-Location).Path 'frontend'
    Start-Process -FilePath 'cmd.exe' -WorkingDirectory $frontend -ArgumentList '/k', 'title TRAMAVIREL - Angular && npm.cmd start'
}
```

El lanzador compila las tres APIs en secuencia antes de abrir las terminales. Si una compilación falla, no inicia las aplicaciones. Cuando finalicen las compilaciones, el lanzador abre tres terminales (Auth, Clientes y Cobros). El comando adicional abre Angular en una cuarta terminal. Déjalas abiertas. Espera a que las APIs indiquen `Now listening on` y Angular indique su dirección local. Si alguna falla, no continúes. El lanzador comprueba los puertos y no mata procesos de otras aplicaciones. No imprime JWT ni transmite su clave a Angular.

| Servicio | Dirección de desarrollo |
|---|---|
| TRAMAVIREL (navegador) | http://localhost:4200 |
| Auth | http://localhost:5101/swagger |
| Clientes | http://localhost:5102/swagger |
| Cobros | http://localhost:5103/swagger |

Desde otra terminal (cualquier carpeta) comprueba las seis rutas:

```powershell
foreach ($port in 5101,5102,5103) {
    foreach ($path in 'health','health/ready') {
        $url = "http://localhost:$port/$path"
        $result = Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 10
        Write-Host "$url -> $($result.StatusCode)"
    }
}
```

Deben responder 200. `health` prueba disponibilidad y `health/ready` dependencias; no sustituyen la comprobación SQL de la sección 3. No publiques Swagger ni HTTP de desarrollo en producción. Abre el navegador y escribe `http://localhost:4200`.

## 6. Primer ingreso y MFA

1. Introduce el correo y la contraseña que creaste en el comando 2. Si el Administrador Global todavía no ha verificado MFA, aparecerá automáticamente **Protege tu cuenta**. No podrás entrar a organizaciones ni a otros módulos hasta completar MFA; actualizar la página o cambiar la URL no elimina este requisito. Puedes cerrar sesión y continuar más tarde.
2. Confirma tu contraseña y pulsa **Configurar autenticador**. Se muestra una clave TOTP; no compartas esa clave ni tomes capturas de ella. Si actualizas la página antes de activar MFA, confirma nuevamente tu contraseña para obtener la clave.
3. Abre Microsoft Authenticator en el teléfono → agregar cuenta → otra cuenta (TOTP) → introducir código/clave manualmente; utiliza la clave que muestra la aplicación. Si la versión del autenticador no permite entrada manual, usa otro TOTP compatible. Mantén hora automática en el teléfono.
4. Introduce el código vigente de 6 dígitos y pulsa **Activar MFA**. Se cierran sesiones anteriores; vuelve a iniciar sesión con correo, contraseña y código vigente. No desactives MFA para el Global.
5. Comprueba que puedes entrar al panel y consultar organizaciones. Inicialmente las bases son nuevas; crea solo datos ficticios de prueba. La recuperación de cuenta por correo no está habilitada en esta ruta.

Alternativa de activación: Postman, solicitudes 01.01–01.04 de la [guía](../postman/TESTING-GUIDE.es.md). Si ya activaste MFA por Angular, **no repitas 01.02/01.03**; empieza por 01.04. No compartas capturas de tokens, claves o contraseñas.

## 7. Probar con Postman

En Postman Desktop pulsa Import y selecciona los dos archivos de la carpeta `postman` dentro de `TRAMAVIREL` en tu carpeta de usuario de Windows: `Orqelith.postman_collection.json` y `Orqelith.postman_environment.example.json`. Selecciona el entorno importado en el selector superior. Configura localmente `adminEmail`, `adminPassword`, `adminCodigoMfa` (código vigente, no secreto), `authUrl=http://localhost:5101`, `clientesUrl=http://localhost:5102`, `cobrosUrl=http://localhost:5103`. No exportes ni sincronices las credenciales o tokens.

Ejecuta 00.04–00.06, luego 01.04 si MFA ya está habilitado, 01.08 (espera los códigos indicados en el índice). Si MFA no está activo, sigue el flujo 01.01–01.04. Antes de cualquier solicitud, configura `confirmarValidacion=BD_AISLADA_VERIFICADA` solo tras comprobar los tres destinos reales; no es una verificación automática del servidor. Sigue [guía Postman](../postman/TESTING-GUIDE.es.md) e [índice de solicitudes](../postman/TESTING-GUIDE.es.md). No ejecutes el Runner global ni repitas cobros/pagos a ciegas.

## 8. Uso diario: detener y volver a iniciar

Para detener, cierra sesión en el navegador. En cada una de las cuatro terminales tituladas TRAMAVIREL pulsa `Ctrl+C`; si npm pregunta si termina el proceso, confirma. Cuando vuelva el cursor escribe `exit`. No uses `taskkill /IM dotnet.exe` ni mates todos los procesos Node. SQL Server queda iniciado como servicio Windows. Puedes apagar el PC normalmente.

Para iniciar de nuevo, abre Windows PowerShell desde Inicio y copia el bloque completo. No importa en qué carpeta se abra la terminal:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'No se encontro la raiz del proyecto TRAMAVIREL. Revisa la seccion 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\INICIAR_LOCAL.ps1' -PathType Leaf)) {
        throw 'No se encontro el script. Revisa la descarga.'
    }
    if (Get-NetTCPConnection -LocalPort 4200 -State Listen -ErrorAction SilentlyContinue) {
        throw 'Puerto 4200 ocupado. Deten solo tu propio frontend.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
    if ($LASTEXITCODE -ne 0) { throw 'El comando no finalizo correctamente.' }
    $frontend = Join-Path (Get-Location).Path 'frontend'
    Start-Process -FilePath 'cmd.exe' -WorkingDirectory $frontend -ArgumentList '/k', 'title TRAMAVIREL - Angular && npm.cmd start'
}
```

Abre `http://localhost:4200`. No repitas el comando 1 ni el 2, no reinstales dependencias y no generes una clave JWT nueva. Después de una actualización autorizada sigue el procedimiento de actualización del código y dependencias antes de arrancar. Las bases históricas `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb` **no se renombran ni migran automáticamente**. Los scripts históricos que mencionan esas bases no son instrucciones para esta instalación nueva.

## 9. Errores frecuentes y seguridad

| Problema | Acción |
|---|---|
| Error `-File` / archivo `.ps1` no existe | Copia el bloque completo de la sección correspondiente: incluye el cambio de carpeta y la verificación del script. Si falla la ruta, revisa la sección 2. No repitas la instalación. |
| SDK/Node no encontrado | Instala versión indicada y abre nueva consola. |
| SQL no conecta | Comprueba `MSSQL$SQLEXPRESS`, servidor/instancia, usuario de Windows y permisos. No habilites acceso remoto. |
| Error `DataSource` | El nuevo script usa claves canónicas de `SqlConnectionStringBuilder`; si reaparece, verifica la versión descargada y registra el error exacto. |
| Base/configuración ya existe | No sobrescribir, eliminar o ejecutar `-AllowExisting`. Revisa el destino y usa la ruta de actualización. |
| Overrides/User Secrets detectados | Usa una cuenta Windows limpia. No borres la configuración privada de otras aplicaciones. |
| Puerto ocupado | Cierra solo tu instancia de TRAMAVIREL o pide ayuda para identificar el proceso. No mates procesos automáticamente. |
| JWT/MFA inválido | Mantén la misma cuenta Windows y archivos privados; no sustituyas la clave ni desactives MFA. La rotación explícita de JWT usa `ROTAR_JWT_LOCAL_SEGURO.ps1` con APIs detenidas y confirmación; invalida JWT anteriores y puede requerir nuevo login. |
| 401/403/404/409/429 | Revisa autenticación, permisos, alcance, conflicto o límite temporal. Identity bloquea tras 5 intentos por 15 minutos; no repitas login agresivamente. |
| Error `CS2012` / DLL bloqueada | Detén únicamente las terminales de TRAMAVIREL con Ctrl+C. El lanzador compila las APIs de forma secuencial y las inicia sin recompilar. Si persiste, revisa qué proceso mantiene el archivo abierto; no desactives el antivirus ni borres bases de datos. |
| Error compilación/migración | Detén el flujo y conserva el primer error sin datos sensibles. No generes migraciones ni elimines bases para resolverlo. |
| No aparece `/swagger` | Confirma entorno `Development` y puertos `5101/5102/5103`. |
| `401` con token presente en Postman | Puede estar vencido/revocado; haz login/contexto nuevamente. Tener variable no garantiza JWT válido. |
| `403` para administrador | Comprueba rol, permisos, `org_id` y requisitos de MFA de la sesión vigente (máximo absoluto 8 h). El Administrador Global debe completar MFA antes de administrar organizaciones. |
| `404` al acceder a persona de otra empresa | Puede ser resultado **esperado** por aislamiento tenant. |
| `409` en idempotencia/sobrepago | Puede ser una prueba negativa **aprobada**; revisa el Test Results. |
| Correo pendiente | Deshabilitado por defecto: usar activación administrativa sin invitación. |
| Reset contraseña invalida token | Recuperación puede revocar sesiones; vuelve a iniciar sesión con credenciales actualizadas. |
| Instalar Docker consume recursos | Docker es opcional; SQL Server local + `dotnet run` no requieren WSL 2. |
| Revocar una sesión devuelve `204` sin efecto visible | `DELETE /api/auth/sessions/{sid}` limita la operación a las sesiones propias. Con un JWT válido y un GUID no vacío, devuelve `204` incluso si no encuentra una sesión revocable. Comprueba el identificador con `POST /api/auth/sessions` usando otra sesión vigente de la misma cuenta y verifica que el JWT revocado devuelve `401` en `GET /api/auth/session/validate`. |

HTTP, Windows Authentication con permisos de creación, certificado SQL de desarrollo y DPAPI son decisiones exclusivas de la prueba local. No se modificaron autenticación, políticas, endpoints ni contratos del producto.


Si Angular devuelve `Cannot POST /auth-api/api/auth/login`, arráncalo desde `frontend` con `npm.cmd start` (el script carga `proxy.conf.json`). No uses `ng serve` sin proxy. Un 401 de Auth es una respuesta distinta; comprueba sesión, credenciales y contexto sin desactivar MFA.

## 10. Comprobación final

Abre una ventana de Windows PowerShell desde Inicio y copia el bloque completo para comprobar el instalador sin modificar bases de datos:

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath (Join-Path $HOME 'TRAMAVIREL')
    if (-not (Test-Path -LiteralPath '.\Orqelith.sln' -PathType Leaf)) {
        throw 'No se encontro la raiz del proyecto TRAMAVIREL. Revisa la seccion 2.'
    }
    if (-not (Test-Path -LiteralPath '.\scripts\TEST_LOCAL_SETUP.ps1' -PathType Leaf)) {
        throw 'No se encontro el script. Revisa la descarga.'
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\TEST_LOCAL_SETUP.ps1
    if ($LASTEXITCODE -ne 0) { throw 'El comando no finalizo correctamente.' }
}
```

Comprueba 38 migraciones, seis rutas de salud HTTP 200, acceso Global con MFA, solicitudes iniciales Postman y reinicio sin repetir configuración. Consulta [pruebas](TESTING.es.md). No compartas credenciales ni capturas de secretos.
