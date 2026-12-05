# Cambios de la revisión vigente / Current revision changes

## Unreleased
- Sustituir license-checker por un control nativo de licencias, eliminar glob de su cadena transitiva e integrar pruebas y política de licencias en CI. / Replace license-checker with native license checks, remove glob from its transitive chain, and integrate license tests and policy checks into CI.

- Auditoría transaccional del consumo de códigos MFA, sin SMTP ni migración; rollback ante fallo de escritura. / Transactional MFA recovery-code consumption audit, without SMTP or migration; rollback on audit write failure.
- CI frontend exige compilación de producción. / Frontend CI requires a production build.
- PR #27: variables de conexión de las tres APIs y EF Core con prefijo `TRAMAVIREL_`, scripts, Docker, pruebas y documentación alineados. / PR #27: three API and EF Core connection variables use the `TRAMAVIREL_` prefix; scripts, Docker, tests and documentation aligned.
- Consolidación documental bilingüe: guías vigentes, responsabilidades diferenciadas y resultados centralizados en TESTING. / Bilingual documentation consolidation: current guides, distinct responsibilities and centralized results in TESTING.

- Arquitectura modular con controladores, servicios, repositorios, interfaces y reglas separadas; versiones NuGet centralizadas. / Modular architecture with separated controllers, services, repositories, interfaces and rules; centralized NuGet versions.
- Autenticación con respuestas genéricas, MFA protegido, prevención de reutilización TOTP, códigos de recuperación de uso único y cola de recuperación de contraseña persistente. / Generic authentication responses, protected MFA, TOTP replay protection, single-use recovery codes and durable password recovery queue.
- Sesiones rotativas, revocación, validación remota sin caché y límites centralizados. Transición RS256 disponible, no activada. / Rotating sessions, revocation, uncached remote validation and centralized limits. RS256 transition available, not active.
- Identidad documental canónica, concurrencia comercial y administrativa, restricciones SQL de integridad financiera, pagos idempotentes y Outbox persistente sin publicador. / Canonical document identity, commercial and administrative concurrency, SQL financial integrity constraints, idempotent payments and persistent Outbox without a publisher.
- Diseño Emerald, componentes reutilizables, protección de borradores ante conflictos, actualización silenciosa y aislamiento de avisos SignalR. / Emerald design, reusable components, draft protection on conflicts, silent refresh and isolated SignalR notifications.
- Pruebas automatizadas, control OpenAPI, integración SQL aislada y colección Postman de 115 solicitudes con plantilla de 105 variables. / Automated tests, OpenAPI gate, isolated SQL integration and 115-request Postman collection with a 105-variable template.

Resultados y límites / Results and limits: [Español](docs/TESTING.es.md#resultados-de-validación-local) · [English](docs/TESTING.md#local-validation-results). No se asigna versión publicada ni se afirma preparación productiva. / No published version or production readiness is claimed.
