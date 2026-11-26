> **Estado vigente (25/11/2026):** [Aceptación técnica y checklist de producción](ACCEPTANCE-2026-11-25.es.md). 225/225 pruebas automatizadas, cero fallidas u omitidas; auditorías NuGet/npm previas sin vulnerabilidades detectadas (antes del ajuste refresh). Este corte sustituye cifras y pendientes históricos contradictorios.

> **Actualización de seguridad vigente:** [Guía de seguridad y aceptación](SECURITY-HARDENING.es.md). Incluye rate limit general, CSP, recuperación de 30 min, confirmación de correo de 24 h, migración de secretos MFA, Gitleaks, CodeQL y evidencia CI. Las instrucciones anteriores que contradigan esta guía quedan sustituidas.

# Índice de documentación — Orqelith

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

[English](INDEX.md) · [Inicio](../README.es.md)

Esta documentación describe el backend **actual** y diferencia de manera explícita las funciones implementadas de las previstas.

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
