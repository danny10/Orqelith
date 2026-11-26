# Docker Compose — entorno local opcional

[English](DOCKER.md) · [Demo rápida para evaluadores](DEMO-ALIGNERR.es.md) · [Documentación técnica](README.es.md)

Docker **no es necesario para publicar el repositorio ni para continuar trabajando con Visual Studio y SQL Server local**. La configuración incluye un SQL Server 2022 **independiente dentro de Docker**, con un volumen propio. No consulta ni altera las tres bases que ya existen en SSMS en el equipo.

## Requisitos

- Docker Desktop con contenedores Linux habilitados (o Docker Engine + Compose).
- Recursos suficientes para SQL Server; se recomiendan al menos 2 GB disponibles para el servicio SQL además de memoria para las APIs.
- Puertos locales **5101, 5102, 5103 y 14333** libres. Docker publica estos puertos únicamente en `127.0.0.1` (no en interfaces de red externas).
- No ejecutar a la vez las APIs locales de Visual Studio y las de Docker en los mismos puertos.

## Configuración local sin secretos versionados

En la raíz del proyecto, copiar `.env.example` como `.env` (archivo ignorado por Git):

```powershell
Copy-Item .env.example .env
```

Editar `.env` con valores secretos exclusivos para Docker. `SQL_SA_PASSWORD` debe cumplir los requisitos de complejidad de SQL Server; usar un valor largo con mayúsculas, minúsculas, números y símbolos. Evitar `;`, comillas y saltos de línea, porque el valor forma parte de una cadena de conexión. `JWT_KEY` debe tener al menos 32 bytes UTF-8 y ser la misma para las tres APIs Docker. No reutilizar credenciales, claves ni conexiones de la instalación SQL del equipo.

**Nunca** compartir, subir o copiar `.env` al repositorio. Si se cambia la contraseña de un contenedor ya inicializado, editar `.env` no cambia automáticamente el login `sa` dentro del volumen SQL persistente.

## Inicio sencillo para la demo (recomendado)

Desde PowerShell en la raíz:

```powershell
.\scripts\INICIAR_DEMO_DOCKER.ps1
.\scripts\VERIFICAR_DEMO_DOCKER.ps1
```

El primer comando **se ejecuta por decisión del usuario** y automatiza la secuencia manual de abajo: crea `.env` con credenciales aleatorias privadas solo si falta, prepara el SQL independiente de Docker, aplica las migraciones existentes y levanta las APIs. El segundo verifica operaciones con datos ficticios. En Linux/macOS usar `bash ./scripts/INICIAR_DEMO_DOCKER.sh`. Consulta [guía del evaluador](DEMO-ALIGNERR.es.md). El script respeta las bases SQL existentes del equipo y nunca sobreescribe `.env`.

## Primer arranque (migraciones manuales)

Ejecutar desde la carpeta donde está `Orqelith.sln`:

```powershell
docker compose up -d sqlserver
docker compose --profile tools run --build --rm migrate
docker compose up -d --build auth clientes cobros
docker compose ps
```

La acción `migrate` aplica **las migraciones existentes** a las bases `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb` **dentro del SQL Server de Docker**. Usa las variables que apuntan al nombre de servicio `sqlserver,1433`, no a `localhost` del equipo. No crea migraciones nuevas ni las ejecuta automáticamente al iniciar las APIs.

El primer comando solo arranca SQL. El segundo requiere una decisión explícita del desarrollador para crear/actualizar las bases Docker. La ejecución puede fallar si Docker no está disponible, faltan recursos, la contraseña no cumple requisitos o la descarga de imágenes/NuGet está bloqueada.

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

Técnicamente sí, pero **no está configurado en este ejemplo**. Requeriría habilitar TCP, un usuario SQL con permisos limitados, reglas de red y un destino explícito como `host.docker.internal`. No es recomendable mezclar ese modo con el volumen Docker y **no es necesario** para GitHub o Alignerr. El entorno predeterminado mantiene un SQL independiente.

## Alcance de verificación

Este repositorio contiene la configuración y los scripts para ejecutar el entorno. El build, arranque real de contenedores y las migraciones deben comprobarse en un equipo con Docker, .NET y acceso a los paquetes; no se afirma que hayan sido ejecutados durante la generación del paquete.
