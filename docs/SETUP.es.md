# Instalación local desde cero — Windows sin Docker

[English](SETUP.md) · [Índice](INDEX.es.md)

## Requisitos

- Windows 10/11, PowerShell 5.1 o 7, Git, **.NET 10 SDK**, Postman.
- **SQL Server local** (Developer, Express o equivalente) en funcionamiento, con acceso por autenticación Windows y permisos para crear bases. SQL Server Management Studio es opcional.
- No son necesarios WSL 2, Docker, Mailpit ni Visual Studio para iniciar las tres APIs.

> **Seguridad:** utiliza bases **nuevas y vacías**. El script se niega a operar sobre bases Orqelith ya existentes, salvo aceptación explícita. No altera conexiones guardadas en SSMS ni bases de otros proyectos.

## Instalación recomendada (repositorio recién clonado)

```powershell
# En la carpeta raíz del repositorio:
dotnet --version
powershell -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1
```

El asistente local realiza estas tareas: verifica .NET/SQL; exige servidor `localhost`, `.` o instancia local explícita; revisa que las tres bases `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb` NO existan; genera una **clave JWT aleatoria única compartida** para los tres servicios; escribe `appsettings.Development.json` (ignorado por Git); restaura la herramienta `dotnet-ef`; aplica las **migraciones EF existentes**, sin crear migraciones nuevas ni alterar otras bases.

Para SQL Server Express, por ejemplo:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer '.\SQLEXPRESS'
```

El script usa Integrated Security y no solicita ni guarda credenciales de SQL Server. Si ya tienes las bases de Orqelith, **no** uses este flujo de preparación para usuarios nuevos sobre tu instalación sin revisarla.

## Iniciar las tres APIs

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
```

Se abrirán tres terminales. Alternativamente, ejecuta en terminales distintas:

```powershell
dotnet run --project OrqelithAuth --launch-profile http
dotnet run --project OrqelithClientes --launch-profile http
dotnet run --project OrqelithCobros --launch-profile http
```

| Servicio | Swagger | Health |
|---|---|---|
| Auth | http://localhost:5101/swagger | http://localhost:5101/health |
| Clientes | http://localhost:5102/swagger | http://localhost:5102/health |
| Cobros | http://localhost:5103/swagger | http://localhost:5103/health |

## Primer Administrador Global

No hay una contraseña ni un administrador por defecto. En un entorno nuevo y recién migrado:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
```

El script ejecuta el comando offline `--bootstrap-global`, solicita un **correo nuevo** y una contraseña fuerte de al menos 12 caracteres (con mayúsculas, minúsculas, número, símbolo y variedad). El servidor de Auth debe estar detenido durante este paso para evitar archivos bloqueados. El bootstrap impide crear un segundo Global si ya existe uno.

Después inicia Auth y utiliza la carpeta **01** de Postman para login; si aún no tienes MFA, usa la carpeta **02**: `mfa/setup` devuelve un `secret` que debes registrar en tu aplicación TOTP, y `mfa/enable` utiliza un código de esa cuenta. Repite el login y selecciona una organización en la carpeta **03**.

Para probar multiempresa (carpetas 06–08), da de alta dos cuentas demo y confirma su correo usando Mailpit/SMTP, o la utilidad offline de desarrollo documentada en [Correo](MAIL.es.md). Nunca uses contraseñas compartidas entre usuarios.

## Instalación manual / autenticación SQL

Si el script no corresponde a tu instancia, configura las tres cadenas de conexión `ConnectionStrings:DefaultConnection` mediante archivos `appsettings.Development.json` **privados** o variables `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING`, `COBROS_DB_CONNECTION_STRING`. Usa distintas bases; define `Jwt:Key` **idéntica** en las tres APIs y de al menos 32 bytes; `Jwt:Issuer=OrqelithAuth`, `Jwt:Audience=OrqelithApis`. Configura `Services:ClientesBaseUrl=http://localhost:5102/` en Cobros. No publiques esta configuración.

Aplica migraciones explícitamente, revisando la instancia destino antes de cada comando:

```powershell
dotnet tool restore
dotnet ef database update --project OrqelithAuth --startup-project OrqelithAuth --context AuthDbContext
dotnet ef database update --project OrqelithClientes --startup-project OrqelithClientes --context ClientesDbContext
dotnet ef database update --project OrqelithCobros --startup-project OrqelithCobros --context CobrosDbContext
```

El repositorio incluye migraciones y snapshots. **No** ejecutes `migrations add InitialCreate` sobre un proyecto con migraciones existentes.

## Pruebas

```powershell
dotnet restore Orqelith.sln
dotnet test Orqelith.sln --filter 'Category!=SqlServer'
```

Las pruebas SQL requieren bases de integración independientes y configuración revisada: ver [Pruebas](TESTING.es.md). Luego sigue [Postman](POSTMAN.es.md).
