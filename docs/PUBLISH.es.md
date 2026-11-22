# Preparar y publicar Orqelith en GitHub

[English](PUBLISH.md)

## Regla principal

**Trabajar en una COPIA limpia, no sobre la carpeta local actual.** El directorio de desarrollo puede contener secretos y conexiones privadas. El historial Git de un directorio comprometido también puede conservarlos después de borrarlos.

## Checklist antes del primer push

- [ ] Confirmar que esta copia corresponde **al código local más reciente y que funcionó**, incluida la corrección `OrqelithCommon/Realtime` y el HTML actualizado.
- [ ] Revisión manual de autoría y derechos de todo el código. Ningún archivo, secreto o configuración perteneciente a terceros sin autorización.
- [ ] Comprobar que no están `appsettings.Development.json`, `.env`, credenciales, JWT, claves, logs, `.vs`, `bin`, `obj`, respaldos SQL, Postman de trabajo ni datos personales.
- [ ] `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\COMPROBAR_PUBLICACION.ps1` (control conservador, no reemplaza revisión humana).
- [ ] Revisar `.gitignore`, `git status`, `git diff --cached`, todos los archivos staged y cualquier `git log` heredado; crear repo nuevo sin historial de secretos si es necesario.
- [ ] En un clon NUEVO instalar SQL, restaurar, migrar, bootstrap y abrir las tres APIs siguiendo `README.es.md`.
- [ ] Ejecutar tests, regresiones POST 401/403/A-B, pruebas SignalR y `dotnet list Orqelith.sln package --vulnerable --include-transitive`.
- [ ] Verificar que Postman ejemplo no contiene tokens reales, y que las guías coinciden con la versión final.
- [ ] Publicar solo tras corregir las alertas. El README debe señalar tareas de producción aún pendientes.

## Comandos Git (después de validar la copia)

```powershell
git init
git add .
git status --short
git diff --cached --stat
git commit -m "docs: publish Orqelith backend portfolio baseline"
git branch -M main
git remote add origin https://github.com/TU_USUARIO/TU_REPOSITORIO.git
git push -u origin main
```

No ejecutes los dos últimos comandos hasta crear un repositorio vacío bajo tu propia cuenta GitHub y revisar los cambios staged. Nunca publiques el proyecto local con secretos. La ausencia de coincidencias de un escáner **no garantiza** que no exista información sensible.
