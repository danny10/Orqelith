# Preparación y publicación en GitHub

[English](GITHUB.md) · [Documentación](README.es.md)

Tramavirel puede publicarse como **repositorio de código fuente**, incluso si las tres bases SQL Server existen únicamente en el computador del desarrollador. GitHub no necesita conectarse a SQL; su workflow ejecuta compilación y pruebas xUnit no SQL.

## Material publicable

- Solución `Orqelith.sln`, proyectos, fuentes C#, migraciones existentes, tests, scripts seguros, Postman y documentación bilingüe.
- `.github/workflows/ci.yml` ejecuta `restore`, `build` Release y `test --filter 'Category!=SqlServer'`.
- `docker-compose.yml` es **opcional para desarrollo** y define SQL Server con datos propios dentro de Docker; no afecta las bases del equipo.

## Antes de subir

1. Descomprimir el paquete de publicación en **una carpeta nueva** y conservar el proyecto local original sin reemplazarlo.
2. Revisar el contenido de `.gitignore`, `appsettings.json` y archivos `.example`, y no trasladar `.env`, `appsettings.Development.json`, respaldos, claves JWT ni secretos del equipo.
3. Desde la raíz, ejecutar `dotnet test Orqelith.sln --filter "Category!=SqlServer"` (PowerShell 7) o `dotnet test Orqelith.sln --filter "Category!=SqlServer"` si ya existe una sesión PowerShell. Requiere .NET 10. **No** se conecta a SQL; solo verifica restore, compilación y pruebas no SQL.
4. Revisar los archivos a versionar con Git. Una vez inicializado el repositorio, ejecutar `./scripts/VERIFICAR_ANTES_GITHUB.ps1` y revisar el informe privado generado. El script no publica nada.
5. Comprobar que no se ha incorporado código/datos privados de terceros y que se tienen derechos para publicar todo el contenido.
6. Decidir la licencia. Sin un archivo de licencia explícito, otras personas no reciben automáticamente permiso para reutilizar o redistribuir el código.

## Primer push (acción manual, requiere cuenta GitHub)

Crear un repositorio **vacío y sin README autogenerado** en la cuenta GitHub propia. Desde la carpeta de publicación:

```powershell
git init
git branch -M main
git add .
git diff --cached --name-only
git diff --cached --check
git status
```

**Inspeccionar la lista antes del commit.** La primera publicación hace pública toda la historia que se envíe al servidor.

```powershell
git commit -m "Initial public Orqelith backend"
git remote add origin https://github.com/USUARIO/REPOSITORIO.git
git push -u origin main
```

Sustituir `USUARIO/REPOSITORIO` por el repo real creado en GitHub. No compartir credenciales por chat; usar autenticación oficial de GitHub (Git Credential Manager, navegador o SSH). El ZIP **no realiza automáticamente un push**.

## Verificación posterior

En GitHub, abrir la pestaña **Actions** y comprobar el resultado del workflow. Si falla, leer los logs y corregir la causa, sin asumir que un archivo YAML válido garantiza una ejecución exitosa. El repositorio no aloja servicios ni bases SQL por el hecho de subirse; Swagger y Postman seguirán apuntando a localhost mientras no se despliegue deliberadamente una API.


## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](PROJECT-STRUCTURE.es.md) · [Postman](POSTMAN.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

Correo real pendiente; no exigir SMTP. Prevalece la guía de instalación y activación administrativa. PR #10 integrado; nueva revisión de Postman pendiente de ejecución.
