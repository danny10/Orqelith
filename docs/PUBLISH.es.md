# Gestión de versiones y publicación

[English](PUBLISH.md) · [Índice](INDEX.es.md)

Referencia para mantenimiento del repositorio. Para instalar la aplicación, consulta la [guía de Windows](SETUP.es.md).

## Flujo de cambios

1. Preparar una rama a partir de la versión vigente y realizar cambios acotados.
2. Revisar el diff, dependencias, licencias, configuración y migraciones aplicables.
3. Ejecutar las pruebas relevantes y los controles de integración continua.
4. Abrir un Pull Request con el alcance y evidencia de validación. Integrar después de la revisión y aprobación.
5. Identificar la versión mediante commit y conservar las evidencias en el historial de cambios.

## Seguridad de publicación

Conservar secretos, claves MFA, tokens, conexiones privadas, archivos de entorno, datos, logs y respaldos fuera del repositorio. Revisar archivos e historial con controles de detección de secretos y dependencias. Revocar y rotar credenciales expuestas. Mantener respaldos protegidos y comprobar compatibilidad de esquema antes de actualizar instalaciones.

[Pruebas](TESTING.es.md) · [Seguridad](SECURITY.es.md) · [Respaldo y recuperación](BACKUP-RECOVERY.es.md)
