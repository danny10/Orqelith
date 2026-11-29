> **Referencia vigente (29/11/2026):** [Identidad, compatibilidad y evidencia de la versión base](IDENTITY.es.md). La base `c2a1702` (PR #23) tiene compilación Release local confirmada y CI previo aprobado (329 pruebas backend sin SQL y 33 SQL); el cambio de marca aún requiere validación. Los cortes anteriores se conservan como evidencia histórica.

> **Corte histórico E1-R9 / E6 (29/11/2026):** 12/12 bloques y 40/40 solicitudes P01–P03 aprobados; 551/551 pruebas automatizadas no SQL. Consulte [acta y pendientes](VALIDACION-E1-R9.es.md). Formato C# y Gitleaks del código limpio E5 aprobados; original actualizado, 34/34 migraciones y arranque local confirmado. Las cifras anteriores son históricas. CI remoto, historial Git, CodeQL, pruebas SQL aisladas, instalación limpia y producción pendientes.

> **Corte técnico 27/11/2026:** Fase 3 integrada en `main` (`e136197`, PR #10 y #11). Seis correcciones de endurecimiento validadas localmente y publicadas en la rama `fase4/endurecimiento-preproduccion` hasta `62e08ff`; integración final pendiente al redactar este registro. [Cierre técnico de Fase 4](ENDURECIMIENTO-FASE4.es.md). Las cifras anteriores son históricas.

> **Corte: 27/11/2026, Fase 3 integrada en `main` mediante PR #10 (`400adab`).** 368 pruebas acumuladas y 49 regresiones focalizadas aprobadas; 30/30 migraciones del original. CI ejecutado aprobado; SQL/CodeQL omitidos. Revisión documental estática; instalación limpia y colección nueva pendientes de ejecución. [Evidencia](TESTING.es.md).

> **Actualización de seguridad vigente:** [Guía de seguridad y aceptación](SECURITY-HARDENING.es.md). Incluye rate limit general, CSP, recuperación de 30 min, confirmación de correo de 24 h, migración de secretos MFA, Gitleaks, CodeQL y evidencia CI. Las instrucciones anteriores que contradigan esta guía quedan sustituidas.

# Índice de documentación — Tramavirel

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

[English](INDEX.md) · [Inicio](../README.es.md)

Esta documentación describe el backend y frontend administrativo **actuales** y diferencia de manera explícita las funciones implementadas de las previstas.

1. [Instalación local paso a paso](SETUP.es.md) — Windows sin Docker, SQL Server, configuración privada, MFA.
2. [Guía de Postman](POSTMAN.es.md) — colección completa, variables, órdenes de ejecución y respuestas esperadas.
3. [Arquitectura](ARCHITECTURE.es.md) — microservicios, llamadas HTTP y límites de responsabilidad.
4. [Seguridad y multitenencia](SECURITY.es.md) — sesiones, roles, permisos, MFA y aislamiento.
5. [Modelo de datos](DATA-MODEL.es.md) — tres bases independientes y principales entidades.
6. [Referencia API](API.es.md) — grupos funcionales y rutas de ejemplo.
7. [Pruebas](TESTING.es.md) — automatizadas, manuales y pendientes.
8. [Correo y tokens](MAIL.es.md) — Mailpit opcional, SMTP real y pendientes.
9. [Roadmap](ROADMAP.es.md) — implementado, por validar y planeado.
10. [Publicación en GitHub](PUBLISH.es.md) — exportación de código local y lista de seguridad.
11. [Presentación de portafolio](PORTFOLIO.es.md) — propósito, arquitectura, demostración.
12. [Diagnóstico y solución de problemas](TROUBLESHOOTING.es.md).

## Revisión técnica adicional

- [Estado de auditoría](AUDIT-STATUS.es.md)
- [Índices y pruebas SQL](DATABASE-VALIDATION.es.md)
- [Plan tiempo real](REALTIME-PLAN.es.md)


## Transporte seguro de sesión y validación
Consulta [seguridad y criterios de aceptación](HARDENING.es.md). El refresh JSON solo está disponible para clientes de desarrollo sin contexto de navegador; Angular usa cookie HttpOnly.


## Referencias vigentes de Fase 3

- [Funcionalidades y límites](FEATURES.es.md)
- [Frontend Emerald](FRONTEND.es.md)
- [Desarrollo y formato](DEVELOPMENT.es.md)
- [Evidencia del 27/11](TESTING.es.md)

Las revisiones fechadas son evidencia histórica, no estado actual. Los documentos de especificación antiguos pueden contener planes superados; consultar primero las referencias vigentes.


## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](PROJECT-STRUCTURE.es.md) · [Postman](POSTMAN.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

Correo real pendiente; no exigir SMTP. Prevalece la guía de instalación y activación administrativa. PR #10 integrado; nueva revisión de Postman pendiente de ejecución.

- [Concurrencia comercial E1-P1](CONCURRENCY-COMMERCIAL.es.md) — candidato sobre 160a877, pendiente de validación.
