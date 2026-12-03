# Docker Compose — entorno local opcional

[English](DOCKER.md) · [Escenarios de uso](../README.es.md#capacidades) · [Documentación técnica](../README.es.md#documentación)

Docker **no es necesario para publicar el repositorio ni para continuar trabajando con Visual Studio y SQL Server local**. La configuración incluye un SQL Server 2022 **independiente dentro de Docker**, con un volumen propio. No consulta ni altera las tres bases que ya existen en SSMS en el equipo.

## Requisitos

- Docker Desktop con contenedores Linux habilitados (o Docker Engine + Compose).
- Recursos suficientes para SQL Server; se recomiendan 3 GiB por defecto para SQL más 768 MiB por API y memoria del host.
- Puertos locales **5101, 5102, 5103 y 14333** libres. Docker publica estos puertos únicamente en `127.0.0.1` (no en interfaces de red externas).
- No ejecutar a la vez las APIs locales de Visual Studio y las de Docker en los mismos puertos.

## Configuración privada y primer arranque

Docker es opcional. Use una terminal PowerShell nueva en la raíz del repositorio; las variables son solo del proceso. No guarde secretos en Git. Si ya existen contenedores Auth, respalde el volumen SQL y ambos almacenes Data Protection (Identity y MFA) con la cuenta anterior **antes** de cambiar a la imagen sin root. No recree un Auth existente hasta verificar recuperación de claves; no regenere MFA ni cambie contraseñas de SQL por suposición.

```powershell
$env:SQL_SA_PASSWORD = [System.Net.NetworkCredential]::new('', (Read-Host 'Contraseña SQL exclusiva Docker' -AsSecureString)).Password
$env:JWT_KEY = [System.Net.NetworkCredential]::new('', (Read-Host 'Clave JWT exclusiva Docker (32 bytes como mínimo)' -AsSecureString)).Password
$env:JWT_ISSUER = 'Tramavirel.Docker'
$env:JWT_AUDIENCE = 'Tramavirel.Docker'
docker compose up -d --wait sqlserver
if ($LASTEXITCODE -ne 0) { throw 'Docker SQL startup failed' }
```

La contraseña SQL debe cumplir complejidad y no contener punto y coma, comillas ni saltos de línea. No reutilice credenciales de Windows. El contenedor usa SQL Server 2022 Developer y publica solo `127.0.0.1:14333`. Antes de aplicar migraciones, compruebe que ese puerto corresponde al contenedor (`docker compose port sqlserver 1433`), no a otro SQL. **La ejecución siguiente requiere aprobación explícita de las tres bases Docker.** No ejecutar en las bases funcionales. Se usan las herramientas EF existentes desde el host .NET 10, no un contenedor de migración adicional:

```powershell
$mapping = docker compose port sqlserver 1433
if ($LASTEXITCODE -ne 0 -or $mapping -ne '127.0.0.1:14333') { throw 'Unexpected Docker SQL endpoint' }
dotnet tool restore
if ($LASTEXITCODE -ne 0) { throw 'EF tool restore failed' }
$targets = @(
    @{ Project='OrqelithAuth'; Variable='TRAMAVIREL_AUTH_DB_CONNECTION_STRING'; Context='AuthDbContext'; Database='OrqelithAuthDb' },
    @{ Project='OrqelithClientes'; Variable='TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING'; Context='ClientesDbContext'; Database='OrqelithClientesDb' },
    @{ Project='OrqelithCobros'; Variable='TRAMAVIREL_COBROS_DB_CONNECTION_STRING'; Context='CobrosDbContext'; Database='OrqelithCobrosDb' }
)
foreach ($target in $targets) {
    $previous = [Environment]::GetEnvironmentVariable($target.Variable, 'Process')
    $cs = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $cs['Data Source'] = '127.0.0.1,14333'
    $cs['Initial Catalog'] = $target.Database
    $cs['User ID'] = 'sa'
    $cs['Password'] = $env:SQL_SA_PASSWORD
    $cs['Encrypt'] = $true
    $cs['TrustServerCertificate'] = $true
    try {
        [Environment]::SetEnvironmentVariable($target.Variable, $cs.ConnectionString, 'Process')
        dotnet ef database update --project $target.Project --startup-project $target.Project --context $target.Context
        if ($LASTEXITCODE -ne 0) { throw ('EF failed: ' + $target.Project) }
    } finally { [Environment]::SetEnvironmentVariable($target.Variable, $previous, 'Process') }
}
docker compose up -d --build --wait auth clientes cobros
if ($LASTEXITCODE -ne 0) { throw 'Docker API startup failed' }
docker compose ps
```

No se generan migraciones nuevas. Los tres contenedores API usan usuario sin privilegios, healthcheck HTTP de liveness, límites configurables de memoria y volumen `orqelith_auth_keys` para el home privado de Auth. El volumen SQL original se conserva. En Docker local Linux las claves requieren almacenamiento privado; para producción use almacenamiento cifrado y protección por certificado conforme a [seguridad](SECURITY-HARDENING.es.md). Puede fijar referencias verificadas por digest mediante `DOTNET_SDK_IMAGE`, `DOTNET_RUNTIME_IMAGE` y `SQL_SERVER_IMAGE`; los valores predeterminados siguen las líneas de mantenimiento 10.0/2022. No se afirma que sean imágenes fijadas por digest. Cierre la terminal al finalizar. No imprima `docker compose config` con secretos activos.

## Validación funcional en Docker

Con los servicios arriba:

```powershell
Invoke-RestMethod http://localhost:5101/health
Invoke-RestMethod http://localhost:5102/health
Invoke-RestMethod http://localhost:5103/health
```

Swagger de desarrollo: `http://localhost:5101/swagger`, `http://localhost:5102/swagger`, `http://localhost:5103/swagger`. Importar la colección Postman y ejecutarla con los puertos de localhost, usando exclusivamente información ficticia. Los `/health` verifican que el proceso responde, **no** prueban que se haya conectado a SQL; para eso verificar operaciones de las APIs.

Para ver errores: `docker compose logs --tail 100 auth clientes cobros sqlserver`.

## Política de comunicación interna

En Docker de **desarrollo únicamente**, Cobros llama a Clientes por `http://clientes:8080/`. Esta excepción exige simultáneamente `ASPNETCORE_ENVIRONMENT=Development`, `Services__AllowDockerHttpInDevelopment=true`, el hostname exacto `clientes` y el puerto `8080`. No se habilita para producción ni para dominios arbitrarios. En otro entorno debe configurarse **HTTPS** entre servicios, con certificados válidos y tráfico autenticado; la red Docker no es cifrado TLS.

## Detener sin perder datos

```powershell
docker compose down
```

Los datos del contenedor permanecen en el volumen `orqelith_sql_data`. **No ejecutar `docker compose down -v` si se necesitan conservar sus datos**, porque elimina el volumen. Esto no afecta a SQL Server instalado por separado en Windows.

## ¿Se puede usar el SQL Server instalado en Windows desde Docker?

Técnicamente sí, pero **no está configurado en este ejemplo**. Requeriría habilitar TCP, un usuario SQL con permisos limitados, reglas de red y un destino explícito como `host.docker.internal`. No es recomendable mezclar ese modo con el volumen Docker y **no es necesario** para la instalación local. El entorno predeterminado mantiene un SQL independiente.

## Alcance de verificación

Este repositorio contiene la configuración y los scripts para ejecutar el entorno. El build, arranque real de contenedores y las migraciones deben comprobarse en un equipo con Docker, .NET y acceso a los paquetes; no se afirma que hayan sido ejecutados durante la generación del paquete.
