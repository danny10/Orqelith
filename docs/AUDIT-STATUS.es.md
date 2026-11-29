> **Referencia vigente (29/11/2026):** [Identidad, compatibilidad y evidencia de la versión base](IDENTITY.es.md). La base `c2a1702` (PR #23) tiene compilación Release local confirmada y CI previo aprobado (329 pruebas backend sin SQL y 33 SQL); el cambio de marca aún requiere validación. Los cortes anteriores se conservan como evidencia histórica.

> **Corte técnico 27/11/2026:** Fase 3 integrada en `main` (`e136197`, PR #10 y #11). Seis correcciones de endurecimiento validadas localmente y publicadas en la rama `fase4/endurecimiento-preproduccion` hasta `62e08ff`; integración final pendiente al redactar este registro. [Cierre técnico de Fase 4](ENDURECIMIENTO-FASE4.es.md). Las cifras anteriores son históricas.

> **Evidencia histórica (25/11/2026):** [Aceptación técnica y checklist de producción](ACCEPTANCE-2026-11-25.es.md). 225/225 pruebas automatizadas, cero fallidas u omitidas; auditorías NuGet/npm previas sin vulnerabilidades detectadas (antes del ajuste refresh). Consultar el corte técnico más reciente para el estado actual.

# Estado de auditoría — Tramavirel

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

[English](AUDIT-STATUS.md) · [Índice](INDEX.es.md)

Candidato acumulativo de administración de organizaciones. Requiere compilar y probar antes de publicar.

> **Registro histórico:** las 76 solicitudes y la observación sobre `EnsureCreated` describen una revisión anterior. La colección vigente de la base contiene 207 solicitudes; P01–P03 (40) se aprobaron. Las pruebas de migraciones EF reales se incorporaron en la Fase 4 y la ejecución SQL del PR #23 fue aprobada (33/33). No se afirma ejecución de toda la colección ni certificación de producción.

## Verificación disponible
- Revisión estática de organización del código, controles JWT/MFA, filtros multiempresa, transacciones, migraciones, índices y scripts.
- Archivos de desarrollo privados, carpetas del IDE, binarios y respaldos retirados del paquete público.
- Se reemplazó una colección Postman antigua por la colección multiempresa de **76 solicitudes**.
- Se corrigió el script de lectura SQL `scripts/02_VerificarDatos.sql` para las columnas `UPPER_SNAKE_CASE` reales.
- CI ejecuta compilación y pruebas **sin SQL**; pruebas SQL aisladas disponibles por opt-in.

## Límites: NO confundir con certificación
No se ejecutaron las pruebas xUnit ni una instancia SQL Server en el entorno donde se generó este paquete. La presencia de pruebas, índices o scripts no demuestra su resultado en una instalación limpia. Antes de publicar, ejecutar el procedimiento de [verificación](TESTING.es.md) en Windows, revisar los resultados y comprobar vulnerabilidades de dependencias. `/health` indica disponibilidad del proceso; `/health/ready` añade comprobaciones de dependencias. Falta verificar infraestructura productiva.

## Riesgos de mejora documentados
- Comprobar HTTPS/TLS de entrada y cabeceras de proxy seguro al desplegar detrás de un reverse proxy.
- Responder a recuperación de contraseña sin diferencias observables cuando el proveedor SMTP esté caído para cuentas existentes e inexistentes.
- Medir consultas de mayor volumen antes de incorporar índices adicionales, en especial listados por organización y auditoría.
- Ejecutar migraciones de forma aislada: las pruebas de repositorio usan `EnsureCreated`, que no sustituye el flujo `dotnet ef database update`.
- Verificar el estado de vulnerabilidades NuGet y preparar checks de readiness de SQL y Auth.

**Finalidad:** portafolio backend en desarrollo. No presentarlo como auditado/certificado para producción.
