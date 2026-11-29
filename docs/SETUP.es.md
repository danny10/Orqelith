> **Referencia vigente (29/11/2026):** [Identidad, compatibilidad y evidencia de la versión base](IDENTITY.es.md). La base `c2a1702` (PR #23) tiene compilación Release local confirmada y CI previo aprobado (329 pruebas backend sin SQL y 33 SQL); el cambio de marca aún requiere validación. Los cortes anteriores se conservan como evidencia histórica.

> **Corte histórico E1-R9 / E6 (29/11/2026):** 12/12 bloques y 40/40 solicitudes P01–P03 aprobados; 551/551 pruebas automatizadas no SQL. Consulte [acta y pendientes](VALIDACION-E1-R9.es.md). Formato C# y Gitleaks del código limpio E5 aprobados; original actualizado, 34/34 migraciones y arranque local confirmado. Las cifras anteriores son históricas. CI remoto, historial Git, CodeQL, pruebas SQL aisladas, instalación limpia y producción pendientes.

# Tramavirel — instalación local desde cero (Windows)

[English](SETUP.md) · [Índice](INDEX.es.md)

**Base revisada: `400adab`, PR #10.** Ruta manual de Windows para una instancia local nueva y aislada. Inspección estática; instalación limpia aún no ejecutada. No se necesita SMTP ni Mailpit.


> La identidad comercial es Tramavirel. Las rutas, nombres de solución, bases y configuración técnica que incluyen `Orqelith` son intencionales. No los renombres ni ejecutes migraciones por el cambio de marca. El enlace GitHub permanece con su nombre anterior hasta que el titular renombre el repositorio.

## 1. Requisitos y descarga

Instala Git, el SDK .NET 10 (no solo el runtime), SQL Server 2022 Developer o Express, Node.js 26.13.1 (versión de referencia del proyecto) y Postman. SSMS facilita la inspección de SQL Server, pero no es requisito para ejecutar las API. Angular CLI 22.3.0, Angular Material 22.3.0 y Vitest 4.1.12 proceden del lockfile del frontend; no hace falta instalar Angular CLI globalmente. No se requiere Docker, WSL ni Visual Studio para esta ruta. Instala el motor SQL con Database Engine Services y SSMS desde los sitios oficiales; usa el SDK x64 de .NET 10, Git for Windows, Node.js y Postman de sus distribuidores oficiales. No instalar paquetes Angular globales para sustituir los del lockfile. En SSMS elige Database Engine, Server name e Integrated/Windows Authentication. En SQL Server Configuration Manager comprueba que el servicio de la instancia esté Running. La guía no presupone una unidad de disco o nombre de usuario particular.

En PowerShell, elige una carpeta nueva de trabajo, sin reemplazar una instalación existente:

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

Si el repositorio requiere autenticación, autoriza tu cuenta GitHub mediante el mecanismo habitual de Git. No escribas tokens en la URL. Los comandos siguientes parten de la carpeta que contiene `Orqelith.sln`.

## 2. SQL Server y variables de conexión

Usa una instancia local dedicada y vacía para la instalación nueva. En el instalador de SQL Server elige Database Engine Services, autenticación de Windows y agrega tu cuenta como administradora de esa instancia de desarrollo. No uses una cuenta administrativa para las API en producción. En SSMS conéctate a `localhost` (instancia predeterminada) o `localhost\SQLEXPRESS` (si ese es el nombre instalado). Verifica que el servicio SQL Server está iniciado.

| Variable | Base de datos |
|---|---|
| `AUTH_DB_CONNECTION_STRING` | `OrqelithAuthDb` |
| `CLIENTES_DB_CONNECTION_STRING` | `OrqelithClientesDb` |
| `COBROS_DB_CONNECTION_STRING` | `OrqelithCobrosDb` |

No crees manualmente tablas ni cambies datos de otras aplicaciones. Para verificar que esta ruta es realmente una instalación nueva, ejecuta en SSMS conectado a la instancia elegida:

```sql
SELECT name FROM sys.databases
WHERE name IN (N'OrqelithAuthDb', N'OrqelithClientesDb', N'OrqelithCobrosDb');
```

Debe devolver cero filas. Si alguna existe, detente: usa el procedimiento de actualización o una instancia aislada nueva. No elimines bases para continuar.

### Crear las variables desde PowerShell

En la terminal raíz, usa el nombre de instancia que acabas de verificar. El ejemplo no contiene contraseña y emplea autenticación de Windows. `TrustServerCertificate=True` se limita a desarrollo local.

```powershell
$server = 'localhost'
$env:AUTH_DB_CONNECTION_STRING = "Server=$server;Database=OrqelithAuthDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
$env:CLIENTES_DB_CONNECTION_STRING = "Server=$server;Database=OrqelithClientesDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
$env:COBROS_DB_CONNECTION_STRING = "Server=$server;Database=OrqelithCobrosDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
```

Para Express, sustituye solo `$server` por `'localhost\SQLEXPRESS'` antes de crear las variables. Estas variables son del proceso: las terminales hijas las heredan, una consola independiente no. Para conservarlas entre terminales en esta cuenta Windows, y solo si esta cuenta se dedica a esta instalación local, puedes usar:

```powershell
foreach ($name in 'AUTH_DB_CONNECTION_STRING','CLIENTES_DB_CONNECTION_STRING','COBROS_DB_CONNECTION_STRING') {
    [Environment]::SetEnvironmentVariable($name, [Environment]::GetEnvironmentVariable($name, 'Process'), 'User')
}
```

Abre una terminal nueva para comprobar la persistencia. Alternativa gráfica: busca **Editar las variables de entorno de tu cuenta** en Windows, pulsa **Nueva** en Variables de usuario, introduce cada nombre y su cadena correspondiente. No crees simultáneamente una variable genérica `ConnectionStrings__DefaultConnection` para los tres servicios: podría hacer que varios servicios apunten a la misma base. No guardes contraseñas SQL o claves JWT en variables persistentes de Windows sin evaluar su exposición; no están cifradas por ese mecanismo.

### Verificación sin imprimir secretos

```powershell
foreach ($name in 'AUTH_DB_CONNECTION_STRING','CLIENTES_DB_CONNECTION_STRING','COBROS_DB_CONNECTION_STRING') {
    $value = [Environment]::GetEnvironmentVariable($name, 'Process')
    if ([string]::IsNullOrWhiteSpace($value)) { throw "Variable no configurada: $name" }
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($value)
    Write-Host "$name -> $($builder['Data Source']) / $($builder['Initial Catalog'])"
}
```

Confirma servidor y base de cada servicio. Para borrar una variable persistente que ya no corresponde, usa `[Environment]::SetEnvironmentVariable('NOMBRE', $null, 'User')` y cierra/abre las terminales afectadas. Para borrar solo la de la sesión actual usa `Remove-Item Env:\NOMBRE`. No elimines configuraciones de otras instalaciones.

## 3. Configuración privada y JWT

En los tres proyectos del commit revisado los tres `Program.cs` priorizan la variable de conexión específica sobre `ConnectionStrings:DefaultConnection`. Las fábricas de EF priorizan la variable específica, luego `ConnectionStrings__DefaultConnection` y finalmente un destino local predeterminado. **Por tanto no confíes únicamente en el archivo JSON para seleccionar el destino de una migración.** Las conexiones deben verificarse antes de ejecutar EF.

Ruta recomendada de esta guía: archivos privados `appsettings.Development.json` por servicio, a partir de `appsettings.Development.example.json`, y variables explícitas para EF. Los archivos privados no deben versionarse. Genera una clave criptográfica distinta para cada instalación y compártela entre las tres API de esa instalación. `Jwt:Issuer=OrqelithAuth`, `Jwt:Audience=OrqelithApis`; clave de al menos 32 bytes UTF-8. El siguiente bloque prepara los archivos sin mostrar la clave y se niega a sobrescribir configuraciones existentes. Desde la raíz y en la terminal que contiene las tres variables anteriores:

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

No vuelvas a ejecutar este bloque en una instalación configurada: rotar la clave invalida sesiones. Los tres proyectos declaran `UserSecretsId`; consulta la alternativa de User Secrets a continuación. No mezcles fuentes sin comprobar cuál prevalece. El script existente de bootstrap exige el archivo Development de Auth. No copies User Secrets de otra instalación. El archivo `.env.example` corresponde a la opción Docker, no es un requisito de esta instalación. SMTP/Mailpit no son requisitos y sus flujos de entrega de correo no se consideran operativos.

### User Secrets (alternativa privada de desarrollo)

Los tres `.csproj` ya tienen `UserSecretsId`; no ejecutar `dotnet user-secrets init`. ASP.NET Core Development carga `appsettings.json`, `appsettings.Development.json`, User Secrets, variables de entorno y argumentos de configuración en orden de prioridad habitual creciente. Las variables SQL específicas se consultan explícitamente primero en `Program.cs`; las factories de EF no cargan User Secrets. No se recomienda duplicar claves entre mecanismos. El lanzador y bootstrap requieren archivos Development presentes, aunque los valores privados residan en User Secrets.

Para configurar JWT mediante User Secrets en vez de guardar la clave en JSON, desde raíz en una instalación nueva, usar la misma clave aleatoria `$key` en los tres proyectos:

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

Esta alternativa sustituye el valor JWT de los tres servicios; usar solo en instalación nueva, antes de arrancar. Si eliges User Secrets, deja `Jwt.Key` vacío en los tres JSON privados. El bloque genera la clave y la limpia. La CLI puede exponer temporalmente argumentos a procesos locales; no escribir una clave literal en el historial. Los User Secrets no están cifrados: restringir acceso a la cuenta Windows. En la ruta principal no hace falta este bloque. No ejecutar `dotnet user-secrets list` en capturas ni compartir su salida. Antes de iniciar, comprobar que no hay overrides de otra instalación (`Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, `ConnectionStrings__DefaultConnection`, variables específicas, User Secrets). No modificar secretos de otra copia que use el mismo `UserSecretsId`.

### Autenticación SQL alternativa

La ruta probada históricamente usa Windows Auth. Para autenticación SQL (si la instancia admite modo mixto), provisiona un login exclusivo de desarrollo con permisos suficientes para crear/migrar sus bases, y una cuenta de ejecución de privilegio mínimo para producción. Construye cadenas mediante `SqlConnectionStringBuilder` y solicita la contraseña de forma oculta; evita ponerla en comandos, variables persistentes o archivos versionados. No habilitar `sa` ni reutilizar credenciales de otros sistemas. La sintaxis es `Server=...;Database=...;User ID=...;Password=...;Encrypt=True;TrustServerCertificate=True;` solo en local. Esta modalidad no ha sido probada aquí; el script SETUP_WINDOWS solo admite Windows Auth.

## 4. Restaurar, compilar y migrar

Desde la raíz, en la misma terminal con las variables SQL verificadas:

```powershell
dotnet restore Orqelith.sln
dotnet tool restore
dotnet build Orqelith.sln -c Release --no-restore
```

Detente si hay errores. `dotnet tool restore` recupera dotnet-ef 10.0.15 según `.config/dotnet-tools.json`. Para crear el esquema usa las migraciones ya incluidas, no crees una migración inicial nueva. Ejecuta una a una y comprueba el resultado antes de la siguiente:

```powershell
dotnet ef database update --project OrqelithAuth --startup-project OrqelithAuth --context AuthDbContext
```
```powershell
dotnet ef database update --project OrqelithClientes --startup-project OrqelithClientes --context ClientesDbContext
```
```powershell
dotnet ef database update --project OrqelithCobros --startup-project OrqelithCobros --context CobrosDbContext
```

En SSMS selecciona cada base y ejecuta `SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;`. El corte E6 tiene Auth 18, Clientes 7 y Cobros 9 (34 en total). Las últimas migraciones son `20261128020000_ConcurrenciaMembresias`, `20261128010000_ConcurrenciaClientes` y `20261128010100_ConcurrenciaCobros`, respectivamente. La cantidad no sustituye verificar identificadores y orden. Si falla una migración, no continúes ni ejecutes `Down` a ciegas.

## 5. Crear el primer Administrador Global (offline)

Con Auth detenido y las bases ya migradas, desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
```

Introduce un correo nuevo bajo tu control y una contraseña de al menos 12 caracteres, 4 distintos, con mayúscula, minúscula, dígito y símbolo. El script pide la contraseña de forma oculta, utiliza `--bootstrap-global` y elimina/restaura las variables temporales. La implementación crea un usuario activo con correo confirmado, asigna el rol `AdministradorGlobal`, registra `BOOTSTRAP_GLOBAL` y rechaza un segundo administrador global mediante ese bootstrap. No hay credenciales predeterminadas. No lo repitas si ya existe un Global ni alteres roles directamente por SQL.

Resultado previsto por el código: `Administrador Global creado. Active MFA antes de administrar organizaciones.`

## 6. Iniciar las API y verificar

Desde la raíz, en la terminal que tiene las variables específicas, usa tres ventanas hijas o consolas con configuración verificada. Alternativa manual al lanzador:

```powershell
dotnet run --project OrqelithAuth --launch-profile http
```
```powershell
dotnet run --project OrqelithClientes --launch-profile http
```
```powershell
dotnet run --project OrqelithCobros --launch-profile http
```

Cada comando ocupa su propia terminal. Desde una cuarta terminal, comprueba `http://localhost:5101/health`, `:5102/health`, `:5103/health` y las tres rutas `/health/ready`. Espera 200. Health prueba disponibilidad del proceso; readiness comprueba dependencias, no identifica por sí solo la base SQL. Swagger está disponible en `/swagger` bajo Development. No publiques Swagger ni HTTP local en producción.

Puedes usar `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1` desde la terminal configurada; abre tres ventanas con perfiles `http`, no inicia Angular. El script exige los archivos Development. Confirma cada consola.

## 7. Primeras pruebas con Postman

Importa la colección y el entorno de ejemplo sin secretos. Selecciona el entorno local, configura `adminEmail`, `adminPassword`, `adminCodigoMfa` (vacío antes de configurar MFA; luego código TOTP vigente). Nunca guardes el secreto TOTP en el entorno exportado. Para habilitar envíos, establece `confirmarValidacion=BD_AISLADA_VERIFICADA` solo tras verificar físicamente las tres conexiones aisladas. No es prueba técnica del destino. La colección usa `authUrl`, `clientesUrl`, `cobrosUrl`. En una instalación nueva, Health y login preceden a MFA; después de habilitar MFA (204), se revocan sesiones y debes repetir login con el código vigente antes de administrar organizaciones. La clave devuelta por `mfa/setup` se registra manualmente en tu autenticador; no compartirla. No ejecutar Runner global. Continúa con [Postman](POSTMAN.es.md) y su índice de solicitudes. No se han ejecutado las nuevas peticiones de esta revisión.

## 8. Angular

Desde la raíz abre una terminal independiente:

```powershell
Set-Location .\frontend
npm.cmd ci
npm.cmd run build
npm.cmd start
```

Detente ante errores de instalación o compilación. Abre `http://localhost:4200`, inicia sesión con el Global y su TOTP. Angular usa el proxy local y no requiere una clave JWT en el navegador. Las pantallas administrativas están disponibles; no se atribuyen interfaces comerciales aún planificadas.

## 9. Mantenimiento y diagnóstico

- `DataSource` no admitida en Windows PowerShell: usar el constructor con una cadena de conexión explícita o las claves canónicas del builder. `scripts/SETUP_WINDOWS.ps1` del commit 400adab conserva ese patrón. Por ello esta guía utiliza la ruta manual; no se modifica el script en esta entrega.
- SQL no conecta: verifica nombre de instancia, servicio iniciado y permisos. No desactives cifrado indiscriminadamente.
- JWT inválido entre servicios: comprueba coherencia de Issuer/Audience y clave sin imprimirla, y el contexto de organización. No desactives validación de firma, expiración ni MFA.
- 401/403/404/409/429: distinguen autenticación, permisos, alcance del recurso, conflictos y limitación temporal. No repitas login agresivamente. La política Identity bloquea tras 5 intentos por 15 minutos; rate limiting es un mecanismo separado y deberá calibrarse al desplegar.
- MFA: preserva `%LOCALAPPDATA%\Orqelith\MfaKeys` o el `Security:MfaKeyDirectory` configurado fuera del repositorio. Las claves protegidas con DPAPI dependen de la cuenta Windows. No borres las claves para intentar resolver un error.
- Instalación existente: no utilices el bootstrap ni el asistente de instalación nueva. Detén escrituras, respalda código, SQL y claves privadas, verifica historial de migraciones, aplica solo las pendientes y comprueba los datos existentes. No copies configuraciones privadas de validación.

**Pendiente de aceptación:** ejecutar una instalación nueva en una instancia aislada Windows/SQL Server y recorrer Postman. La guía ha sido contrastada estáticamente con los scripts, Program.cs, factories, plantillas, manifiestos y DTO del archivo entregado. No se ejecutaron estos comandos en Windows.
