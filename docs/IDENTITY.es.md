# Tramavirel — identidad y compatibilidad

[English](IDENTITY.md) · [Inicio](../README.es.md)

TRAMAVIREL (antes Orqelith) es una plataforma modular de gestión empresarial en desarrollo, con diseño Emerald. El cambio de identidad no altera su comportamiento ni constituye un nuevo producto funcional. El [logotipo aprobado](assets/tramavirel-logo.png) fue generado con asistencia de IA; la [licencia](../LICENSE) reserva únicamente los derechos legítimamente poseídos. No se afirma registro de marca, derecho de autor ni exclusividad gráfica. El repositorio permanece privado hasta decisión expresa del titular.

## Compatibilidad técnica

Se conservan `Orqelith.sln`, las rutas y nombres de proyectos .NET, namespaces, ensamblados, configuración Angular/npm, identificadores y archivos Postman, Docker, workflows, variables, rutas de API, cabeceras, cookies, claves de almacenamiento y MFA, JWT, bases y migraciones. No efectuar un reemplazo global de Orqelith por Tramavirel. El nombre de GitHub y las carpetas locales no se cambian por este paquete. El antiguo SVG se conserva como recurso histórico; las vistas de marca utilizan el nuevo PNG local.

## Evidencia y alcance

- Base Git `c2a1702`, PR #23, de 29/11/2026: 329 pruebas backend sin SQL y 33 SQL aprobadas en CI de la revisión candidata; checks post-merge confirmados por el responsable; restauración NuGet, compilación Release y EF CLI 10.0.15 confirmados en validación local.
- Evidencia anterior E1-R9: 12/12 bloques, 40/40 solicitudes Postman y 222 pruebas Vitest; no atribuir estos resultados a la nueva identidad sin ejecutar su validación.
- B3: restauración de archivos 20/20 con SHA-256; recuperación de bases SQL no probada. SDK/runtime local, CodeQL/Semgrep y recuperación SQL aplazados; no cambiar el entorno global ni intervenir otros proyectos. RS256 pendiente, fuera de esta entrega.
- La entrega de identidad modifica solo presentación y documentación, no métodos, contratos, dependencias, pruebas ni esquema. Validar compilación y presentación en claro/oscuro, login, cambio inicial de contraseña, menú y favicon antes de integrar.
- Contabilidad, recursos humanos, nómina y nuevos módulos pertenecen al [roadmap](ROADMAP.es.md); no se presentan como implementados.
- El registro DNDA aún no se ha radicado; declarar asistencia de IA y confirmar alcance de autoría humana antes de radicar. No confundir con registro de marca ante la SIC.
