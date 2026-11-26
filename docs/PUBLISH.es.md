# Publicar en GitHub — guía segura

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

[English](PUBLISH.md) · [Índice](INDEX.es.md)

## Regla más importante: publicar la fuente local verdadera

Este kit incorpora un **snapshot de referencia reconstruido a partir de los archivos disponibles durante la preparación**. Los cambios posteriores realizados directamente en `%USERPROFILE%\Desktop\Orqelith` **no son accesibles aquí**. Antes de publicar, ejecuta el **exportador incluido en la raíz del KIT** `PREPARAR_PUBLICACION_DESDE_LOCAL.ps1`: copia el código de tu carpeta local **sin modificarla**, inserta esta documentación y Postman, excluye archivos privados y genera una carpeta para revisión. No publiques un snapshot anterior si tu código local ha cambiado.

```powershell
# Desde la carpeta del kit descargado, no desde Orqelith:
powershell -ExecutionPolicy Bypass -File .\PREPARAR_PUBLICACION_DESDE_LOCAL.ps1
```

**No realiza `git push`.** Revisa la carpeta generada y confirma que `Orqelith.sln`, las tres APIs, sus migraciones y las correcciones finales (MFA de sesión y límites 15/30 min/8 h y los dos modos SMTP) provienen de tu código local.

## Inspección antes del primer push

1. `git status`, `git diff --cached --name-only`, `git diff --cached` y `git ls-files` deben revisarse.
2. Ejecuta `powershell -ExecutionPolicy Bypass -File .\scripts\COMPROBAR_PUBLICACION.ps1` desde el directorio exportado. Un resultado correcto es **preliminar**, no una auditoría de seguridad.
3. No publiques `appsettings.Development.json`, `.env`, `.env.local`, secretos JWT, contraseñas SQL/SMTP, tokens TOTP, exportaciones Postman usadas, backups, `.bak`, logs, `.git` previo ni datos personales.
4. Verifica autoría/licencias de código y documentación, incluyendo bibliotecas de terceros y cualquier código empresarial ajeno.
5. Revisa particularmente el historial de Git antes de publicar: borrar un secreto del último commit **no lo borra de commits anteriores**. Si existe historial sensible, crea un repositorio limpio solo con archivos revisados y rota secretos expuestos.
6. Conserva `appsettings.json` **públicos y vacíos de secretos**, migraciones, `.gitignore`, documentos ES/EN y entorno Postman *example*.

## Publicación manual (tras revisión)

```powershell
git init
git add .
git diff --cached --name-only
# Lee cada archivo nuevo, especialmente config y scripts.
git commit -m "docs: publish Orqelith multi-tenant backend portfolio"
git branch -M main
git remote add origin https://github.com/TU_USUARIO/TU_REPOSITORIO.git
git push -u origin main
```

El destino de GitHub debe ser **un repositorio tuyo**. No incluimos usuario ni URL inventados. Puedes hacerlo privado primero mientras revisas permisos y contenido; sigue los requisitos de visibilidad de la candidatura de Alignerr cuando la presentes.

## Qué declarar a un evaluador

“Proyecto personal en desarrollo, implementado con .NET 10, SQL Server, Identity/JWT y seguridad multiempresa. Incluye Clientes, Cobros, pagos transaccionales e idempotencia. Documentación bilingüe y pruebas Postman. Inventario, ventas, facturación y frontend aún en roadmap. Correo SMTP integrado, entrega todavía por verificar.”
