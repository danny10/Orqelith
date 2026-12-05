# Desarrollo local

Esta guía cubre el mantenimiento diario de una instalación ya configurada; para descargar, instalar y crear las bases por primera vez, sigue [SETUP](SETUP.es.md). No repitas el instalador para arrancar una instalación existente.

## Requisitos

- SDK .NET 10 y herramienta `dotnet-ef` del manifiesto local (restauración con `dotnet tool restore`).
- SQL Server 2022 o compatible, usando **una conexión independiente destinada a Tramavirel**.
- Visual Studio / VS Code / CLI (opcionales) y Git; Postman opcional. Docker es opcional; el entorno de contenedores requiere validación práctica independiente.

## Configuración privada

Cada servicio usa primero la variable de conexión específica y, en su ausencia, `ConnectionStrings:DefaultConnection` de la configuración local privada.

| Servicio | Variable | Configuración adicional |
| --- | --- | --- |
| Auth | `TRAMAVIREL_AUTH_DB_CONNECTION_STRING` | `Jwt__Issuer`, `Jwt__Audience`, `Jwt__Key`, opcional `Jwt__AccessTokenMinutes` |
| Clientes | `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING` | Los mismos parámetros de validación JWT |
| Cobros | `TRAMAVIREL_COBROS_DB_CONNECTION_STRING` | JWT + `Services__ClientesBaseUrl` |

Para Cobros, usar `http://localhost:5102/` únicamente en Development local o una URL HTTPS válida en otros entornos. No subir claves de firma, credenciales, tokens ni datos reales. Los `appsettings.Development.example.json` son plantillas sin credenciales utilizables.

## Ejecución

1. Trabajar sobre la conexión SQL de Tramavirel, sin modificar conexiones guardadas de otros proyectos en SSMS.
2. Configurar variables de conexión, emisor, audiencia y clave JWT coherentes en las tres APIs.
3. Desde la raíz: `dotnet restore Orqelith.sln` y `dotnet tool restore` cuando se necesite EF CLI.
4. **Solo si se decidió actualizar las bases de Tramavirel**, ejecutar las migraciones explícitas del [Modelo de datos](DATA-MODEL.es.md), verificando primero instancia y base.
5. Iniciar el perfil compartido de Visual Studio o ejecutar `dotnet run --project ./OrqelithAuth --launch-profile http` y equivalentes de Clientes y Cobros.
6. Swagger en `http://localhost:5101/swagger`, `http://localhost:5102/swagger`, `http://localhost:5103/swagger` en Development. `GET /health` indica respuesta del proceso; `GET /health/ready` comprueba disponibilidad de dependencias.
7. Importar `postman/Orqelith.postman_collection.json` para los ejemplos. Usar solo datos ficticios y limpiar variables de sesión antes de exportar.

## Convenciones

- Controladores para HTTP y autorizaciones; servicios para negocio; repositorios para persistencia; DTO/Mapper para contratos.
- Nada de consultas directas a bases ajenas: para integrar APIs usar sus contratos HTTP.
- Migraciones manuales, con destino revisado; no regenerar migraciones iniciales ni modificar tablas existentes por conveniencia.
- Excluir de Git secretos, `bin/`, `obj/`, `.vs/`, ZIP y respaldos.

## CI y contenedores

`.github/workflows/ci.yml` restaura, compila Release y ejecuta pruebas no SQL y, en un job separado, integración SQL aislada automáticamente en push y pull request. Consulta [Pruebas](TESTING.es.md). [Docker Compose](DOCKER.es.md) es opcional y usa una instancia SQL independiente; la excepción de HTTP interno está limitada a Development y debe validarse en ejecución real. Las migraciones de bases de trabajo siguen siendo manuales y requieren autorización. TRAMAVIREL permanece en desarrollo local; el despliegue productivo y CD se difieren hasta definir un entorno y requisitos operativos aprobados.

## Control de licencias frontend

Desde `frontend`, con Node.js 26.13.1 y npm 11.20.0 (entorno local validado), ejecutar `npm.cmd ci`, `npm.cmd run licenses:test`, `npm.cmd run licenses` y `npm.cmd audit --audit-level=low`. En Linux usar `npm` en lugar de `npm.cmd`. El workflow `frontend.yml` ejecuta las pruebas y el control después de instalar las dependencias; conserva el umbral de auditoría existente.

El control nativo de Node.js y npm sustituye `license-checker` sin añadir dependencias. Revisa el lockfile v3, incluidas dependencias transitivas y opcionales, compara los metadatos instalados y comprueba los problemas del árbol mediante `npm ls`. Solo excluye la raíz propia. La política admite MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, 0BSD, BlueOak-1.0.0, MPL-2.0, Python-2.0, CC-BY-4.0, CC-BY-3.0, CC0-1.0 y las expresiones explícitas Apache-2.0 AND BSD-3-Clause y MIT AND CC-BY-3.0. Las expresiones nuevas o desconocidas requieren revisión; no ampliar la lista para aprobar un pipeline. Las dependencias opcionales ausentes se permiten, pero sus licencias en el lockfile se comprueban.

El informe JSON y el código de salida permiten auditar el resultado. El control no certifica los textos legales ni sustituye la revisión de avisos, atribuciones, obligaciones de distribución y archivos sujetos a MPL-2.0 antes de distribuir. No cambia la licencia propietaria de TRAMAVIREL. Un resultado de npm audit refleja los avisos conocidos en el momento de ejecución.

## Formato aprobado

C# cuatro espacios, 120 caracteres recomendados; `.editorconfig` y `dotnet format whitespace` con exclusión de migraciones, snapshots y fuentes generadas. No aplicar `dotnet format style` indiscriminadamente. Angular: configuración de [Frontend](FRONTEND.es.md), `npm.cmd run format:check`. Mantener `package-lock.json` y dependencias sin cambios por formato. Comparar diferencias y usar commits separados de formato; no confiar solo en `git diff -w`. Hooks y gates de formato CI presentes; configurar el editor local. Para iniciar la instalación existente no regenerar claves, migraciones ni MFA.

## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](ARCHITECTURE.es.md#estructura-del-repositorio) · [Postman](../postman/TESTING-GUIDE.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

## Gestión de versiones

GitHub contiene las fuentes, migraciones, pruebas, scripts y documentación, no aloja las bases SQL ni las APIs. Descarga desde `main` con la [guía de instalación](SETUP.es.md). Para mantener el proyecto:

1. Trabajar en una rama acotada a partir de la revisión aprobada.
2. Revisar el diff, licencias, dependencias, configuración y migraciones aplicables.
3. Ejecutar pruebas y controles de CI pertinentes.
4. Abrir un PR con el alcance, impacto, reversión y resultados verificados; integrar solo tras revisión y aprobación.
5. Identificar la versión por commit y mantener el CHANGELOG.

Excluir configuraciones privadas, credenciales, logs, copias de seguridad y datos reales. Revisar secretos en árbol e historial antes de compartir. Una actualización documental no requiere migraciones.
