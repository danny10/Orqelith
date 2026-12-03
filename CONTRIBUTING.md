# Contributing / Contribuciones

[Español](#español) · [English](#english)

## English

### Authorization and ownership

Tramavirel is an independent proprietary project. See [LICENSE](LICENSE). Public visibility, if enabled, is for inspection and professional evaluation; it does not make this an open-source project. External code contributions are not accepted by default. Obtain the maintainer's written approval and agree on the applicable contribution and intellectual-property terms before submitting code or other protected material. A pull request alone does not transfer ownership. Do not submit employer or client code, NDA material, third-party content without appropriate rights, or real personal data. Disclose AI assistance and third-party material accurately where relevant to authorship, provenance and license compliance.

### Engineering workflow for authorized contributors

1. Start from the approved `main` revision in an independent environment; follow [setup](docs/SETUP.md) and [architecture](docs/ARCHITECTURE.md).
2. Create a focused branch and limit changes to the approved scope. Preserve API contracts, service boundaries, tenant isolation, authorization, MFA, session behavior and the Emerald UI design.
3. Use DTOs, server-side validation, parameterized data access and secure configuration. Keep secrets, local settings containing credentials, real personal data and backups out of Git.
4. Add or update xUnit/Vitest tests as applicable. Validate backend and frontend changes with the commands in the [testing guide](docs/TESTING.md). SQL integration tests require an explicitly authorized isolated local instance; never use working or production databases.
5. Keep affected Spanish and English documentation consistent with implemented behavior. Describe migration, compatibility, rollback and security implications where applicable. Never present unexecuted tests as passed.
6. Submit a focused pull request with scope, rationale and actual validation evidence. Obtain maintainer approval and successful applicable CI checks before merging. CI runs isolated SQL integration on push and pull request; local SQL integration remains opt-in. A skipped job is not a passing test.

### Security and data

Report vulnerabilities through [SECURITY.md](SECURITY.md), not public contribution channels. Use synthetic test data and authorized environments only. Do not include unrelated workspaces, employer repositories or private credentials in contributions or evidence.

## Español

### Autorización y propiedad intelectual

Tramavirel es un proyecto independiente y propietario. Consulta [LICENSE](LICENSE). Si se habilita la visibilidad pública, su propósito será la consulta y evaluación profesional; esto no lo convierte en un proyecto de código abierto. No se aceptan contribuciones externas de código por defecto. Obtén aprobación escrita del responsable y acuerda las condiciones de contribución y propiedad intelectual aplicables antes de enviar código u otro material protegido. Un pull request por sí solo no transfiere la titularidad. No envíes código de empleadores o clientes, material sujeto a acuerdos de confidencialidad, contenido de terceros sin los derechos correspondientes ni datos personales reales. Declara con exactitud la asistencia de IA y los materiales de terceros cuando sean relevantes para la autoría, procedencia y cumplimiento de licencias.

### Flujo de ingeniería para colaboradores autorizados

1. Parte de la revisión aprobada de `main` en un entorno independiente; consulta [instalación](docs/SETUP.es.md) y [arquitectura](docs/ARCHITECTURE.es.md).
2. Crea una rama específica y limita los cambios al alcance aprobado. Conserva los contratos API, límites de microservicios, aislamiento multiempresa, autorización, MFA, comportamiento de sesiones y diseño Emerald.
3. Usa DTO, validación del servidor, acceso parametrizado a datos y configuración segura. Mantén fuera de Git los secretos, ajustes locales con credenciales, datos personales reales y respaldos.
4. Añade o actualiza pruebas xUnit/Vitest según corresponda. Valida los cambios de backend y frontend con la [guía de pruebas](docs/TESTING.es.md). Las pruebas de integración SQL requieren una instancia local aislada y expresamente autorizada; nunca uses bases de trabajo o producción.
5. Mantén la documentación afectada en español e inglés coherente con el comportamiento implementado. Describe migraciones, compatibilidad, reversión e implicaciones de seguridad cuando corresponda. No presentes pruebas no ejecutadas como aprobadas.
6. Presenta un pull request acotado con alcance, justificación y evidencia real de validación. Obtén la aprobación del responsable y los checks de CI aplicables en verde antes del merge. CI ejecuta integración SQL aislada en push y pull request; localmente sigue requiriendo activación explícita. Un job omitido no equivale a una prueba aprobada.

### Seguridad y datos

Reporta vulnerabilidades mediante [SECURITY.md](SECURITY.md), no por canales públicos de contribución. Usa exclusivamente datos sintéticos y entornos autorizados. No incluyas espacios de trabajo ajenos, repositorios laborales ni credenciales privadas en las contribuciones o evidencias.
