# Security policy / Política de seguridad

[Español](#español) · [English](#english)

## English

### Scope and supported versions

Tramavirel is an independent project under active development. It is not represented as a deployed or certified production service. Security reports should identify the affected commit, preferably on the current `main` branch. No support period or response-time guarantee is established for historical revisions.

### Reporting a vulnerability

Report vulnerabilities privately to the repository maintainer (`danny10`). If GitHub private vulnerability reporting is available and enabled, use **Security and quality → Report a vulnerability**. Otherwise, use an existing authorized private contact channel or ask the maintainer for one without revealing vulnerability details publicly. Do not open public issues or pull requests containing vulnerability details, secrets or exploit evidence.

Provide the affected commit and component, a concise description, prerequisites, minimal reproduction steps in an authorized isolated environment, expected and actual behavior, and potential impact. Redact secrets, personal data, identifiers that expose private information and connection strings. Do not attach database dumps, tokens, MFA secrets, or private keys.

This policy does not authorize testing against systems or data belonging to others. Avoid denial of service, unauthorized access, data modification and access to real user information. Coordinate disclosure privately with the maintainer. There is no bug bounty or guaranteed response timeline.

### Technical references

- [Security and authorization](docs/SECURITY-HARDENING.md)
- [Security hardening](docs/SECURITY-HARDENING.md)
- [Tenant boundaries](docs/SECURITY-MULTITENANCY.md)
- [Testing](docs/TESTING.md)
- [Backup and recovery](docs/BACKUP-RECOVERY.md)

These documents describe technical controls and their limitations. A successful CI run is not a guarantee of security or production readiness.

## Español

### Alcance y versiones soportadas

Tramavirel es un proyecto independiente en desarrollo activo. No se presenta como un servicio productivo desplegado o certificado. Los reportes deben identificar el commit afectado, preferiblemente de la rama `main` vigente. No se establece un periodo de soporte ni un plazo de respuesta garantizado para revisiones históricas.

### Reportar una vulnerabilidad

Reporta las vulnerabilidades de forma privada al responsable del repositorio (`danny10`). Si GitHub permite y tiene habilitado el reporte privado de vulnerabilidades, utiliza **Security and quality → Report a vulnerability**. En caso contrario, utiliza un canal privado autorizado que ya conozcas o solicita uno al responsable sin revelar detalles públicamente. No abras issues ni pull requests públicos con detalles de vulnerabilidades, secretos o evidencias de explotación.

Incluye el commit y componente afectados, descripción breve, requisitos, pasos mínimos de reproducción en un entorno aislado autorizado, comportamiento esperado y obtenido e impacto potencial. Oculta secretos, datos personales, identificadores que revelen información privada y cadenas de conexión. No adjuntes volcados de bases de datos, tokens, secretos MFA ni claves privadas.

Esta política no autoriza pruebas contra sistemas o datos ajenos. Evita la denegación de servicio, accesos no autorizados, modificación de datos y acceso a información de usuarios reales. Coordina la divulgación de forma privada con el responsable. No existe un programa de recompensas ni un plazo de respuesta garantizado.

### Referencias técnicas

- [Seguridad y autorización](docs/SECURITY-HARDENING.es.md)
- [Endurecimiento de seguridad](docs/SECURITY-HARDENING.es.md)
- [Aislamiento multiempresa (inglés)](docs/SECURITY-MULTITENANCY.md)
- [Pruebas](docs/TESTING.es.md)
- [Respaldo y recuperación](docs/BACKUP-RECOVERY.es.md)

Estos documentos describen los controles técnicos y sus limitaciones. Una ejecución de CI satisfactoria no garantiza la seguridad ni la preparación para producción.
