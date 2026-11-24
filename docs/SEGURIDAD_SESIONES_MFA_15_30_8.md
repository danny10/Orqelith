# Orqelith Auth — MFA por login y duraciones de sesión

## Alcance del cambio

Este cambio se limita al **backend** del repositorio GitHub compartido (`OrqelithAuth`, `OrqelithCommon` y pruebas Auth). El proyecto Angular vive en otra carpeta local y **no está incluido en el ZIP GitHub de origen**; los cambios de frontend deben integrarse por separado desde su versión local vigente.

## Reglas

| Protección | Regla |
| --- | --- |
| Access token | Máximo **15 minutos** y nunca más allá del fin absoluto de sesión |
| Inactividad | **30 minutos**, contados a partir de la última actividad del usuario comunicada al backend |
| Límite absoluto | **8 horas desde el login**, sin extensiones por refresh o cambio de empresa |
| MFA/2FA | Se verifica durante **cada login** cuando está activado; no se repite al seleccionar/cambiar empresa dentro de la misma sesión válida |
| Refresh | Rotación de un solo uso; preserva sesión, marca MFA y límites anteriores |
| Revocación | `session/validate`, refresh y operaciones de sesión deben rechazar sesiones revocadas o vencidas |

Las solicitudes automáticas de listados, `session/validate` y `refresh` **no** deben invocar el endpoint de actividad.

## Endpoints relacionados

- `POST /api/auth/login`: contraseña y `codigoMfa` cuando la cuenta tiene MFA activado.
- `POST /api/auth/contexto/{organizacionId}`: seleccionar una empresa con un JWT válido de la sesión actual. No solicitar `codigoMfa` otra vez.
- `POST /api/auth/session/activity`: endpoint autenticado; el frontend lo envía **solo** al detectar una interacción del usuario. No es prueba criptográfica de interacción humana: un cliente que controle sus solicitudes podría simularla; el límite absoluto de 8 horas siempre prevalece.
- `POST /api/auth/refresh`: renueva access/refresh respetando la fecha original de login, inactividad y MFA.
- `GET /api/auth/session/validate`: valida revocación y duración sin prolongar la inactividad.

## Migración EF Core obligatoria

Incluida: `20261123010000_DuracionSesiones`, contexto `AuthDbContext`, base **OrqelithAuthDb**. Agrega `INICIO_SESION_UTC` y `ULTIMA_ACTIVIDAD_UTC` a `RefreshToken` como `datetimeoffset NULL`. Las sesiones anteriores sin marcas válidas necesitan un nuevo login.

Antes de migrar: respaldar `OrqelithAuthDb`, comprobar el servidor/connection string y revisar migraciones pendientes. No modificar las bases de Clientes, Cobros ni otras bases ajenas a esta migración.

En PowerShell desde `C:\Users\dex\Desktop\Orqelith` (con las APIs detenidas):

```powershell
dotnet tool restore
dotnet tool run dotnet-ef -- dbcontext info --project .\OrqelithAuth\OrqelithAuth.csproj --startup-project .\OrqelithAuth\OrqelithAuth.csproj --context AuthDbContext
dotnet tool run dotnet-ef -- migrations list --project .\OrqelithAuth\OrqelithAuth.csproj --startup-project .\OrqelithAuth\OrqelithAuth.csproj --context AuthDbContext
dotnet tool run dotnet-ef -- database update --project .\OrqelithAuth\OrqelithAuth.csproj --startup-project .\OrqelithAuth\OrqelithAuth.csproj --context AuthDbContext
```

No regenerar la migración. La reversión del código **no** revierte automáticamente la base de datos.

## Verificación antes de merge

```powershell
dotnet restore .\Orqelith.sln
dotnet build .\Orqelith.sln -c Release --no-restore
dotnet test .\Orqelith.sln -c Release --no-build --filter 'Category!=SqlServer'
```

Además, verificar manualmente: login con MFA, selección de organizaciones como SuperAdmin y Operador, refresh a los 15 minutos, inactividad real a los 30 minutos, expiración absoluta de 8 horas y revocación entre ventanas. No confundir build con prueba de seguridad integral.

## Nota de integración Angular

El frontend local todavía debe incluir la corrección correspondiente de `AuthService`, monitor de actividad, monitor de revocación, interceptores y Organizaciones. **Esta rama backend no garantiza por sí sola el cierre visual a los 30 minutos**. Sin frontend actualizado, el backend seguirá aplicando los límites sobre sus solicitudes.
