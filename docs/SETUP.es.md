# TRAMAVIREL — instalación desde cero en Windows

[English](SETUP.md) · [Inicio](../README.es.md) · [Índice](INDEX.es.md)

**Base integrada: `17d1982` (29/11/2026).** Esta revisión candidata de instalación aún requiere ejecutar las pruebas en un Windows x64 limpio. No la uses para actualizar una instalación existente ni en el equipo laboral. Para actualización, consulta [respaldo y recuperación](BACKUP-RECOVERY.es.md). No se modifica el esquema, JWT sigue en HS256 y RS256 queda fuera de esta entrega.

## 0. Antes de comenzar

Esta guía es para instalar la aplicación en un PC de pruebas nuevo, sin conocimientos de programación. Necesitas conexión a Internet, permisos para instalar los programas, una cuenta Windows propia y un teléfono para el segundo factor. El repositorio es privado: necesitas autorización para acceder por GitHub o el ZIP de código fuente entregado por el titular.

Elige **Windows PowerShell** (abre Inicio, escribe `Windows PowerShell`, pulsa Enter). No es el símbolo del sistema (CMD). Salvo los instaladores de programas que soliciten permisos, utiliza tu cuenta normal; no ejecutes la aplicación como administrador de Windows. No cambies la política de ejecución global, variables de usuario/sistema, firewall ni configuraciones de otros proyectos. Cada bloque de PowerShell se puede copiar entero y pegar en la terminal; pulsa Enter y espera a que regrese el cursor. Si aparece un error, detente.

## 1. Instalar los programas

Los siete enlaces de descarga de la tabla fueron abiertos por el titular el 29/11/2026. Las versiones indicadas son las de referencia en ese corte. El asistente exige Node.js 26.13.1 para reproducir esta prueba; acepta SDK 10.0.x. No conserves un parche vulnerable: cualquier cambio de versión debe verificarse antes de repetir la prueba. Para Postman y Authenticator utiliza una versión estable compatible y actualizada.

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

![Página real de Git, recorte de captura del titular; referencia del 29/11/2026](assets/install/git-windows.png)

### 1.2 .NET SDK

Abre el enlace de .NET, busca la columna **Compilación de aplicaciones: SDK**, SDK 10.0.404; fila Windows, columna **Instaladores**, `x64`. No descargues exclusivamente ASP.NET Core Runtime ni archivos binarios comprimidos. Ejecuta el instalador, pulsa Install y Close cuando finalice. Si ya tienes SDK 10 con un parche más reciente compatible, no desinstales otro SDK: verifica `dotnet --version` desde la raíz.

### 1.3 SQL Server 2022 Express (obligatorio)

SQL Server es el motor que almacena datos. SSMS, que instalaremos después, es la herramienta gráfica para administrarlo. El enlace específico de Express evita descargar otra versión por error.

1. Selecciona Español y **Descargar** en la página de SQL Server 2022 Express. Ejecuta el instalador `SQL2022-SSEI-Expr.exe` (el nombre puede variar según idioma). Si Windows pide permiso, acepta solo para instalar este programa.
2. Selecciona **Personalizada / Custom** para controlar el nombre de la instancia. Descarga los medios, abre el Centro de instalación y elige **Nueva instalación independiente de SQL Server**. No actualices ni agregues funciones a una instancia ajena.
3. Confirma edición Express y acepta los términos si estás de acuerdo. Atiende los requisitos que el asistente indique. Si aparece la extensión Azure, desmárcala: esta prueba no necesita Azure Arc.
4. En selección de características, selecciona **Servicios de Motor de base de datos / Database Engine Services**. No necesitas Analysis Services, Machine Learning, PolyBase ni otros componentes opcionales.
5. En configuración de instancia, selecciona **Instancia con nombre / Named instance** y escribe `SQLEXPRESS`. No continúes si ya existe esa instancia con datos de otros proyectos. Usa un equipo/instancia de prueba aislado.
6. En configuración del servidor, deja la cuenta de servicio recomendada por el instalador y el inicio de SQL Server en **Automático**. No abras puertos de firewall ni habilites acceso remoto. No cambies cuentas de servicio de otras instancias.
7. En configuración del motor elige **Modo de autenticación de Windows / Windows Authentication Mode** y **Agregar usuario actual / Add Current User** como administrador de la instancia de desarrollo. No habilites `sa` ni modo mixto para esta ruta.
8. Revisa el resumen: Express 2022, SQLEXPRESS, motor de base de datos, autenticación Windows. Pulsa Instalar, verifica éxito, cierra y reinicia si el instalador lo solicita.

Referencia oficial para las pantallas y opciones: [Asistente SQL Server 2022 de Microsoft Learn](https://learn.microsoft.com/es-es/sql/database-engine/install-windows/install-sql-server-from-the-installation-wizard-setup?view=sql-server-ver16#instalar-sql-server-2022). No cambies las opciones de otros servicios del equipo.

En una nueva ventana de Windows PowerShell (cualquier carpeta):

```powershell
Get-Service -Name 'MSSQL$SQLEXPRESS'
```

Debe mostrar `Running`. Si está detenido, abre Inicio → Servicios → SQL Server (SQLEXPRESS) → Iniciar; si no existe, revisa el nombre de la instancia que instalaste.

### 1.4 SSMS 22 (recomendado)

Abre su enlace, pulsa **Descargar el instalador de SQL Server Management Studio 22**, ejecuta `vs_SSMS.exe`, instala SSMS con las opciones básicas. No selecciones cargas adicionales de desarrollo. El instalador puede parecerse al de Visual Studio; no necesitas instalar el IDE Visual Studio.

Abre SQL Server Management Studio desde Inicio. Si no se abre la ventana de conexión, elige Explorador de objetos → Conectar → Motor de base de datos. Introduce:

| Campo | Valor |
|---|---|
| Tipo (si aparece) | Motor de base de datos / Database Engine |
| Servidor | `localhost\SQLEXPRESS` |
| Autenticación | Windows Authentication |
| Base | Predeterminada (`master`) |
| Cifrado | Obligatorio / Mandatory |
| Confiar en el certificado del servidor | Marcar solo para esta conexión de desarrollo local con certificado autofirmado, si es necesario |

![Captura oficial de la ventana de conexión de SSMS (referencia visual, Microsoft Learn)](https://learn.microsoft.com/es-es/ssms/quickstarts/media/ssms-connect-query-sql-server/ssms-21-modern-connection-dialog-preview.png). La captura usa SSMS 21; los campos descritos también están documentados para la interfaz moderna, y su apariencia puede variar. [Tutorial oficial con más capturas](https://learn.microsoft.com/es-es/ssms/quickstarts/ssms-connect-query-sql-server#conexión-a-una-instancia-de-sql-server).

Pulsa Conectar. En Nueva consulta, copia este código y pulsa F5:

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

## 2. Obtener el código fuente

Elige una sola ruta. La carpeta final de esta guía se llama `TRAMAVIREL`, dentro de tu carpeta de usuario (`$HOME`). No sustituye ninguna copia existente.

**A. ZIP (recomendado para la prueba candidata antes del merge):** guarda el ZIP completo del código entregado por el titular, no el ZIP de cambios ni el paquete privado de continuidad. Abre el Explorador de archivos → clic derecho sobre ZIP → Extraer todo. En una terminal ejecuta `(Join-Path $HOME 'TRAMAVIREL')` para obtener la ruta de destino; copia esa ruta al asistente de extracción. Si ya existe la carpeta, elige una nueva y no sobrescribas. La carpeta debe contener `Orqelith.sln`, `scripts`, `frontend`, los tres proyectos y `docs`. Si el extractor creó un nivel extra, entra en la carpeta que contiene la solución; los comandos siguientes parten de esa raíz.

**B. GitHub (cuando la revisión esté integrada):** desde una terminal normal:

```powershell
Set-Location $HOME
if (Test-Path .\TRAMAVIREL) { throw 'La carpeta TRAMAVIREL ya existe; no sobrescribir.' }
git clone https://github.com/danny10/Orqelith.git TRAMAVIREL
if ($LASTEXITCODE -ne 0) { throw 'No se pudo descargar el repositorio.' }
Set-Location .\TRAMAVIREL
git --no-pager log -1 --oneline
```

Autoriza tu cuenta GitHub si es necesario. No pongas tokens en la URL. La URL y los proyectos internos conservan su identificador técnico histórico; no los renombres. Antes del merge el repositorio remoto no contiene necesariamente esta revisión.

Para cualquiera de las rutas, desde Windows PowerShell:

```powershell
Set-Location (Join-Path $HOME 'TRAMAVIREL')
Get-Location
Test-Path .\Orqelith.sln
Test-Path .\scripts\SETUP_WINDOWS.ps1
```

Las dos comprobaciones deben devolver `True`. Si elegiste otra ruta, navega a ella primero. **Todos los comandos de instalación y arranque se ejecutan desde esta carpeta raíz, no desde `frontend` ni `scripts`.**

## 3. Comando 1 — instalar y configurar

Desde la raíz, con SQL Server iniciado y ninguna variable de otra instalación en la terminal, copia y pega:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer 'localhost\SQLEXPRESS'
```

El permiso de ejecución se limita al proceso PowerShell invocado, no cambia la política global. Si tu instancia es la predeterminada usa `-SqlServer 'localhost'`. No uses `-AllowExisting` ni `01_PrepararBases.ps1` para una instalación nueva. El script verifica los destinos antes de restaurar/compilar, instala dependencias locales, compila .NET Release y Angular, genera una clave JWT aleatoria protegida con DPAPI de Windows, prepara las configuraciones privadas y aplica las migraciones ya existentes. No se necesita escribir claves ni contraseñas SQL. No uses la cuenta de Windows administradora de SQL para producción.

| Variable de entorno (solo proceso de cada API o EF) | Base de datos nueva | Migraciones esperadas |
|---|---|---:|
| `AUTH_DB_CONNECTION_STRING` | `TramavirelAuthDb` | 18 |
| `CLIENTES_DB_CONNECTION_STRING` | `TramavirelClientesDb` | 7 |
| `COBROS_DB_CONNECTION_STRING` | `TramavirelCobrosDb` | 9 |
| Total | | 34 |

**No tienes que ejecutar las variables manualmente.** Se generan automáticamente con autenticación de Windows. El siguiente bloque es la referencia exacta lista para copiar únicamente si un técnico necesita usar EF manualmente en una consola separada de esta instalación, después de verificar el destino. No lo ejecutes antes del asistente ni dejes esa consola abierta para arrancar: el lanzador nuevo rechaza overrides ajenos. Las factories de EF no leen los JSON privados y pueden usar un destino histórico si faltan estas variables.

```powershell
$env:AUTH_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelAuthDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:CLIENTES_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelClientesDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:COBROS_DB_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=TramavirelCobrosDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
foreach ($name in 'AUTH_DB_CONNECTION_STRING','CLIENTES_DB_CONNECTION_STRING','COBROS_DB_CONNECTION_STRING') {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new([Environment]::GetEnvironmentVariable($name,'Process'))
    Write-Host "$name -> $($builder['Data Source']) / $($builder['Initial Catalog'])"
}
```

Para instancia predeterminada cambia `localhost\SQLEXPRESS` por `localhost` en las tres líneas. No configures variables de usuario/sistema ni `ConnectionStrings__DefaultConnection` común. Cierra esta consola al terminar. `TrustServerCertificate=True` se limita a esta conexión local de desarrollo; no usar en producción.

El instalador espera 18, 7 y 9 migraciones, y muestra `TRAMAVIREL setup complete` solo después de finalizar. En SSMS, actualiza Bases de datos y ejecuta:

```sql
SELECT N'Auth' AS Service, COUNT(*) AS Migrations FROM TramavirelAuthDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Clientes', COUNT(*) FROM TramavirelClientesDb.dbo.__EFMigrationsHistory
UNION ALL SELECT N'Cobros', COUNT(*) FROM TramavirelCobrosDb.dbo.__EFMigrationsHistory;
```

Resultado esperado: `Auth 18`, `Clientes 7`, `Cobros 9`. Comprueba los identificadores en cada `__EFMigrationsHistory`: últimas migraciones Auth `20261128020000_ConcurrenciaMembresias`, Clientes `20261128010000_ConcurrenciaClientes`, Cobros `20261128010100_ConcurrenciaCobros`. No crees una migración inicial ni tablas a mano. Si falla la instalación, puede haber archivos privados o bases parciales; no borres ni repitas a ciegas. Conserva el error sin información sensible y solicita revisión.

**Configuración privada:** los tres `appsettings.Development.json` contienen las conexiones y no se versionan; `secrets.tramavirel.json` (en la raíz, excluido de Git y Docker) almacena únicamente la clave JWT cifrada mediante DPAPI, que se descifra en el proceso local de cada API. No copies ese archivo a otro usuario/equipo. El directorio MFA es único bajo `%LOCALAPPDATA%\TRAMAVIREL`; no lo borres ni lo compartas. Los identificadores JWT, namespaces y bases preexistentes se conservan. No mezcles User Secrets de otra instalación. Si el asistente detecta variables o User Secrets de otra copia, detente y usa una cuenta Windows limpia; no los borres.

## 4. Comando 2 — crear el Administrador Global

Con las tres bases verificadas y sin la API Auth iniciada, desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
```

Cuando pregunte correo, escribe uno propio o, exclusivamente para prueba local sin correo real, `admin@tramavirel.test`. Pulsa Enter. Cuando pregunte contraseña, escribe una nueva y única de al menos 12 caracteres, con 4 caracteres distintos, mayúsculas, minúsculas, números y símbolos. La escritura está oculta; es normal no ver los caracteres. Pulsa Enter. No hay contraseña de ejemplo universal. Guarda la contraseña en tu gestor personal.

El comando offline crea un Global activo con correo confirmado, asigna `AdministradorGlobal`, registra la auditoría y se niega a crear otro por esta vía. Resultado esperado: `Administrador Global creado. Active MFA antes de administrar organizaciones.` No inyectes credenciales en SQL ni repitas el comando si ya existe un Global. La cuenta SQL de Windows y el Administrador Global de TRAMAVIREL son cuentas diferentes.

## 5. Comando 3 — iniciar todo

Desde la raíz, en una consola nueva si abriste otra para las variables manuales:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
```

Abre cuatro terminales tituladas TRAMAVIREL (Auth, Clientes, Cobros y Angular). Déjalas abiertas. Espera a que las APIs indiquen `Now listening on` y Angular indique su dirección local. Si alguna falla, no continúes. El lanzador comprueba los puertos y no mata procesos de otras aplicaciones. No imprime JWT ni transmite su clave a Angular.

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

1. Introduce el correo y la contraseña que creaste en el comando 2. Abre el menú de tu cuenta → **Seguridad de mi cuenta** (ruta `http://localhost:4200/seguridad` si ya estás autenticado).
2. En Autenticación multifactor, escribe tu contraseña y pulsa **Configurar autenticador**. Se muestra una clave TOTP; no compartas esa clave ni tomes capturas de ella.
3. Abre Microsoft Authenticator en el teléfono → agregar cuenta → otra cuenta (TOTP) → introducir código/clave manualmente; utiliza la clave que muestra la aplicación. Si la versión del autenticador no permite entrada manual, usa otro TOTP compatible. Mantén hora automática en el teléfono.
4. Introduce el código vigente de 6 dígitos y pulsa **Activar MFA**. Se cierran sesiones anteriores; vuelve a iniciar sesión con correo, contraseña y código vigente. No desactives MFA para el Global.
5. Comprueba que puedes entrar al panel y consultar organizaciones. Inicialmente las bases son nuevas; crea solo datos ficticios de prueba. La recuperación de cuenta por correo no está habilitada en esta ruta.

Alternativa de activación: Postman, solicitudes 01.01–01.04 de la [guía](../postman/TESTING-GUIDE.es.md). Si ya activaste MFA por Angular, **no repitas 01.02/01.03**; empieza por 01.04. No compartas capturas de tokens, claves o contraseñas.

## 7. Probar con Postman

En Postman Desktop pulsa Import y selecciona los dos archivos de la carpeta `postman`: `Orqelith.postman_collection.json` y `Orqelith.postman_environment.example.json`. Selecciona el entorno importado en el selector superior. Configura localmente `adminEmail`, `adminPassword`, `adminCodigoMfa` (código vigente, no secreto), `authUrl=http://localhost:5101`, `clientesUrl=http://localhost:5102`, `cobrosUrl=http://localhost:5103`. No exportes ni sincronices las credenciales o tokens.

Ejecuta 00.01–00.06, luego 01.04 si MFA ya está habilitado, 01.05, 01.06 y 01.07 (espera los códigos indicados en el índice). Si MFA no está activo, sigue el flujo 01.01–01.04. Para envíos con escritura, configura `confirmarValidacion=BD_AISLADA_VERIFICADA` solo tras comprobar los tres destinos reales; no es una verificación automática del servidor. Sigue [guía Postman](POSTMAN.es.md) e [índice de solicitudes](../postman/TESTING-GUIDE.es.md). No ejecutes el Runner global ni repitas cobros/pagos a ciegas.

## 8. Uso diario: detener y volver a iniciar

Para detener, cierra sesión en el navegador. En cada una de las cuatro terminales tituladas TRAMAVIREL pulsa `Ctrl+C`; si npm pregunta si termina el proceso, confirma. Cuando vuelva el cursor escribe `exit`. No uses `taskkill /IM dotnet.exe` ni mates todos los procesos Node. SQL Server queda iniciado como servicio Windows. Puedes apagar el PC normalmente.

Al día siguiente abre Windows PowerShell y ejecuta:

```powershell
Set-Location (Join-Path $HOME 'TRAMAVIREL')
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
```

Abre `http://localhost:4200`. No repitas el comando 1 ni el 2, no reinstales dependencias y no generes una clave JWT nueva. Después de una actualización autorizada sigue el procedimiento de actualización del código y dependencias antes de arrancar. Las bases históricas `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb` **no se renombran ni migran automáticamente**. Los scripts históricos que mencionan esas bases no son instrucciones para esta instalación nueva.

## 9. Errores frecuentes y seguridad

| Problema | Acción |
|---|---|
| SDK/Node no encontrado | Instala versión indicada y abre nueva consola. |
| SQL no conecta | Comprueba `MSSQL$SQLEXPRESS`, servidor/instancia, usuario de Windows y permisos. No habilites acceso remoto. |
| Error `DataSource` | El nuevo script usa claves canónicas de `SqlConnectionStringBuilder`; si reaparece, verifica que descargaste el candidato y registra el error exacto. |
| Base/configuración ya existe | No sobrescribir, eliminar o ejecutar `-AllowExisting`. Revisa el destino y usa la ruta de actualización. |
| Overrides/User Secrets detectados | Usa una cuenta Windows limpia. No borres los secretos del proyecto laboral. |
| Puerto ocupado | Cierra solo tu instancia de TRAMAVIREL o pide ayuda para identificar el proceso. No mates procesos automáticamente. |
| JWT/MFA inválido | Mantén la misma cuenta Windows y archivos privados; no sustituyas la clave ni desactives MFA. La rotación explícita de JWT usa `ROTAR_JWT_LOCAL_SEGURO.ps1` con APIs detenidas y confirmación; invalida JWT anteriores y puede requerir nuevo login. |
| 401/403/404/409/429 | Revisa autenticación, permisos, alcance, conflicto o límite temporal. Identity bloquea tras 5 intentos por 15 minutos; no repitas login agresivamente. |
| Error compilación/migración | Detén el flujo y conserva el primer error sin datos sensibles. No generes migraciones ni elimines bases para resolverlo. |

HTTP, Windows Authentication con permisos de creación, certificado SQL de desarrollo y DPAPI son decisiones exclusivas de la prueba local. No se modificaron autenticación, políticas, endpoints ni contratos del producto.

## 10. Aceptación de instalación limpia

Antes del merge, desde la raíz se pueden ejecutar las pruebas del nuevo instalador sin tocar SQL ni datos reales:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\TEST_LOCAL_SETUP.ps1
```

La prueba real debe confirmar siete descargas, versiones, compilación, 34 migraciones, creación Global, seis health checks, login/MFA, cierre, arranque tras reiniciar Windows y Postman inicial. Las capturas de Git y SSMS son referencias, **no evidencia de ejecución de esta revisión**. Registra capturas reales del equipo de prueba sin contraseñas, tokens, claves MFA ni datos personales. No se ha ejecutado Windows/SQL Server en el entorno que preparó esta revisión.
