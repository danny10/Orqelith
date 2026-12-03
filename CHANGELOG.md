# Cambios de la revisión vigente / Current revision changes

## Unreleased

- PF-04: auditoría transaccional del consumo MFA, sin SMTP ni migración; rollback ante fallo de escritura. / Transactional MFA consumption audit, without SMTP or migration; rollback on audit write failure.
- AF-01: CI frontend exige build de producción; build local y 36 ejecuciones de regresión específica aprobados, ejecución remota pendiente. / Frontend CI requires a production build; local build and 36 targeted regression executions passed, remote execution pending.
- Validación local de fase 3: 972 ejecuciones aprobadas; SE-17 sin vulnerabilidades conocidas reportadas; Postman validado manualmente. / Phase 3 local validation: 972 passed executions; SE-17 no known vulnerabilities reported; manual Postman validation.

- Arquitectura modular con controladores, servicios, repositorios, interfaces y reglas separadas; versiones NuGet centralizadas. / Modular architecture with separated controllers, services, repositories, interfaces and rules; centralized NuGet versions.
- Autenticación con respuestas genéricas, MFA protegido, prevención de reutilización TOTP, códigos de recuperación de uso único y cola de recuperación de contraseña persistente. / Generic authentication responses, protected MFA, TOTP replay protection, single-use recovery codes and durable password recovery queue.
- Sesiones rotativas, revocación, validación remota sin caché y límites centralizados. Transición RS256 disponible, no activada. / Rotating sessions, revocation, uncached remote validation and centralized limits. RS256 transition available, not active.
- Identidad documental canónica, concurrencia comercial y administrativa, restricciones SQL de integridad financiera, pagos idempotentes y Outbox persistente sin publicador. / Canonical document identity, commercial and administrative concurrency, SQL financial integrity constraints, idempotent payments and persistent Outbox without a publisher.
- Diseño Emerald, componentes reutilizables, protección de borradores ante conflictos, actualización silenciosa y aislamiento de avisos SignalR. / Emerald design, reusable components, draft protection on conflicts, silent refresh and isolated SignalR notifications.
- Pruebas automatizadas, control OpenAPI, integración SQL aislada y colección Postman de 115 solicitudes con plantilla de 105 variables. / Automated tests, OpenAPI gate, isolated SQL integration and 115-request Postman collection with a 105-variable template.
- Documentación bilingüe alineada con la revisión local. / Bilingual documentation aligned with the local revision.

Resultados y límites / Results and limits: [Español](docs/TESTING.es.md#resultados-de-validación-local) · [English](docs/TESTING.md#local-validation-results). No se asigna versión publicada ni se afirma preparación productiva. / No published version or production readiness is claimed.
