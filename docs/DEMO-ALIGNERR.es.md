# Demo técnica de Tramavirel — ejecución independiente con Docker

[English](DEMO-ALIGNERR.md) · [Inicio](../README.es.md) · [Guía Docker completa](DOCKER.es.md) · [Postman](../postman/README.es.md)

Esta demo está pensada para que cualquier evaluador técnico pueda revisar **el código y el funcionamiento** de las APIs Auth, Clientes y Cobros sin acceso a las bases de datos del autor. La demo **no** es una instalación productiva, no contiene datos reales y no requiere contratar bases de datos externas.

## Qué necesita el evaluador

- Tener Docker Desktop o Docker Engine con el plugin **Docker Compose V2** (contenedores Linux).
- Preferiblemente una computadora **x86-64 / AMD64** compatible con la imagen SQL Server 2022 Linux. En Apple Silicon/ARM la compatibilidad y el rendimiento de SQL Server pueden requerir una máquina x86-64; no se garantiza funcionamiento nativo ARM.
- Recursos suficientes para SQL Server y las tres APIs (recomendado asignar **al menos 4 GB de RAM** a Docker).
- Puertos `5101`, `5102`, `5103` y `14333` desocupados. **No ejecutar las APIs locales de Visual Studio a la vez en estos mismos puertos.**
- Conexión a internet para descargar imágenes oficiales de Microsoft y dependencias NuGet durante el primer build.

**No requiere instalar .NET, SQL Server ni Visual Studio en la computadora del evaluador** para el modo Docker. Solo para usar Postman se necesita la aplicación Postman.

## Windows: un comando desde la carpeta del repositorio (`Orqelith`)

1. Descargar el repositorio y abrir PowerShell en el directorio que contiene `Orqelith.sln`.
2. Verificar que Docker Desktop está **abierto** y configurado para contenedores Linux.
3. Ejecutar:

```powershell
.\scripts\INICIAR_DEMO_DOCKER.ps1
```

Si las políticas de ejecución bloquean scripts, ejecutar la sesión mediante una política temporal y local al proceso, sin alterar la política global:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_DEMO_DOCKER.ps1
```

El script crea `.env` si falta con contraseñas aleatorias privadas **para los contenedores**, valida la configuración, arranca el SQL Server Docker, ejecuta **explícitamente** las migraciones existentes de las tres bases Docker y después construye y arranca las APIs. **Nunca sustituye un `.env` que ya exista.** No aplica migraciones a ninguna base SQL instalada en el equipo anfitrión.

Si ya hay un `.env` anterior, deben ser correctas sus variables `SQL_SA_PASSWORD` y `JWT_KEY`; el script lo reutiliza sin cambiarlo. Al crear uno nuevo no muestra los secretos en pantalla. El archivo `.env` está excluido de Git y del contexto de compilación Docker.

## Linux y macOS: alternativa

```bash
bash ./scripts/INICIAR_DEMO_DOCKER.sh
```

Requiere Bash, OpenSSL y curl. Para comprobar además operaciones reales con SQL desde Linux/macOS, ejecutar `bash ./scripts/VERIFICAR_DEMO_DOCKER.sh` (requiere Python 3); como alternativa se puede usar Postman. El script genera un `.env` privado con permisos restrictivos cuando todavía no existe. Las mismas migraciones se ejecutan **solo por orden explícita del script**.

## Swagger listo para explorar

| API | URL |
| --- | --- |
| Auth (registro, login, refresh) | http://localhost:5101/swagger |
| Clientes (personas y empresas) | http://localhost:5102/swagger |
| Cobros (cobros, pagos y abonos) | http://localhost:5103/swagger |

Cada API tiene una base **dentro del contenedor SQL**: `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb`. Todos los puertos publicados se vinculan solo a `127.0.0.1` y los datos residen en el volumen Docker `orqelith_sql_data`.

## Verificación de extremo a extremo (Windows PowerShell)

```powershell
.\scripts\VERIFICAR_DEMO_DOCKER.ps1
```

Esta prueba ejecuta un flujo real con registros **ficticios**: disponibilidad de las tres APIs, registro y login, creación de persona, creación de cobro con `Idempotency-Key`, abono ficticio de COP 200.000, repetición idempotente y consulta del saldo restante de COP 300.000. No imprime contraseñas ni JWT. **Escribe datos ficticios en la base de Docker a la que apuntan los puertos localhost**; no ejecutarlo mientras las APIs originales de Visual Studio usen esos mismos puertos.

Luego importar `postman/Orqelith.postman_collection.json` y ejecutar las **35 solicitudes** en orden. La colección conserva los métodos y las validaciones originales; algunas respuestas negativas (401, 403 y 409) son esperadas. Ver [guía Postman](../postman/README.es.md).

## Operación, errores y limpieza

```powershell
docker compose ps
docker compose logs --tail 100 auth clientes cobros sqlserver
docker compose down
```

`docker compose down` detiene y elimina los contenedores, **conservando el volumen de SQL**. `docker compose down -v` borra **permanentemente** los datos del volumen Docker: usar solo si se desea eliminar esa demo por completo. Ninguno de los comandos toca las conexiones guardadas de SSMS o las bases SQL instaladas en Windows.

Si falla la preparación inicial, revisar: Docker activo, memoria disponible, puertos ocupados, imágenes/NuGet accesibles y calidad de las contraseñas si se creó `.env` manualmente. Si se reutilizó un volumen SQL antiguo con una contraseña distinta, los cambios en `.env` **no actualizan** la contraseña `sa` ya creada; no borrar el volumen sin saber si contiene datos que interesa conservar.

## Seguridad y alcance

- Modo demostración exclusivo de **desarrollo local**. SQL Server usa `sa` dentro del entorno Docker de ejemplo; no reproducir estas credenciales ni esta arquitectura de acceso en producción.
- Auth emite JWT y los otros servicios validan una misma clave privada local.
- Cobros usa HTTP interno hacia el contenedor Clientes exclusivamente bajo `Development` con autorización explícita de ese host Docker. No está habilitado en producción.
- No compartir `.env`, imágenes o exportaciones con contraseñas/tokens y no utilizar información real de clientes.
- `/health` indica disponibilidad del proceso, **no** acceso SQL. La prueba de extremo a extremo y la colección Postman ejercitan la base de datos.
- Los scripts y Compose fueron sometidos a comprobaciones **estáticas**; un evaluador o el autor debe confirmar el build y la ejecución real en Docker. No se afirma un despliegue certificado ni producción.
