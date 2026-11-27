# Seguridad y autorización

Especificación vigente: [Endurecimiento](SECURITY-HARDENING.es.md), [administración de organizaciones](ORGANIZACIONES_ADMIN.es.md), [aislamiento multiempresa](SEGURIDAD-MULTIEMPRESA.es.md).

La guía vigente explica Identity, autorización, cookies, actualización de datos MFA, sesiones, CSP, rate limit, análisis de dependencias y secretos y evidencia de pruebas. Sustituye los flujos antiguos de registro público y propiedad sin organización. No constituye certificación de despliegue.


## Corte de Fase 3

JWT 15 minutos, inactividad 30 minutos, sesión absoluta 8 horas; MFA obligatorio para Global y al iniciar sesión cuando está habilitado. Refresh HttpOnly rotativo y token de acceso en memoria. Cada servicio valida contexto y permisos; la asignación de sucursal no eleva privilegios. Las altas de módulos se pueden pausar sin revocar operaciones existentes autorizadas. Cuentas personales y espacio privado separados de membresías. Operaciones de aprobación no ejecutan pagos. Los pagos exigen idempotencia y persistencia transaccional. Ver [pruebas](TESTING.es.md). Auditoría de dependencias del 27/11/2026 sin vulnerabilidades conocidas detectadas. Escaneo definitivo de secretos sin hallazgos reportados; CORS/headers y configuración productiva pendientes; rate limits deben ajustarse antes de producción para evitar falsos positivos.

## Validacion criptografica JWT

Los tres microservicios utilizan la configuracion compartida
de OrqelithCommon. La validacion restringe el algoritmo a HS256.
Cuatro pruebas nuevas comprueban HS256, HS384, HS512 y tokens
sin firma. La regresion focalizada de seguridad aprobo 49 casos.
No se modificaron las claves existentes ni las reglas MFA.
