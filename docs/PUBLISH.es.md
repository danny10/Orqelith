# Publicación segura en GitHub

[English](PUBLISH.md) · [Índice](INDEX.es.md)

La Fase 3 todavía no se ha publicado. La última base confirmada de GitHub en la continuidad fue `8ceffb2` (PR #2); comprobar el remoto actual antes de actuar. No usar `git init`, force push ni recrear el repositorio existente.

1. Auditar dependencias, secretos, licencias, configuración productiva y CI de la versión local. No publicar datos, contraseñas, JWT, claves MFA, conexiones privadas, exportaciones Postman usadas, logs, backups, `.env`, bin/obj ni dependencias npm.
2. Respaldar código, bases y configuración del proyecto original fuera del repositorio. Revisar migraciones pendientes y destino SQL; nunca copiar datos/secretos de validación al original. Trasladar solo archivos autorizados, comprobar hashes y realizar regresión focalizada.
3. Obtener clon limpio del repositorio existente, verificar `git status` y remoto. Crear una rama sobre la base actual y trasladar únicamente fuentes/documentos públicos revisados. Separar formato de cambios funcionales cuando sea posible sin restaurar código antiguo.
4. Revisar `git diff`, `git diff --cached`, `git ls-files` e historial; ejecutar `scripts/COMPROBAR_PUBLICACION.ps1` si está presente. Su resultado no sustituye inspección humana ni auditoría de secretos. Si se expuso un secreto, revocarlo/rotarlo y tratar el historial por separado.
5. Integrar controles de formato en CI y verificar hooks sin depender de ellos como seguridad. PR, revisión y CI remoto de la revisión exacta; no merge hasta autorización. Protección de rama y auditoría de dependencias por confirmar.
6. Registrar commit, PR, resultados de CI, migraciones y versión final. No publicar un snapshot antiguo ni declarar el proyecto desplegado. Requisitos productivos y correo real permanecen independientes.

[Pruebas](TESTING.es.md) · [Seguridad](SECURITY.es.md).


## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](PROJECT-STRUCTURE.es.md) · [Postman](POSTMAN.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

Correo real pendiente; no exigir SMTP. Prevalece la guía de instalación y activación administrativa. PR #10 integrado; nueva revisión de Postman pendiente de ejecución.
