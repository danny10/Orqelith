# Documentación técnica de Orqelith

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

[English](README.md) · [Presentación del repositorio](../README.es.md)

Estos documentos describen **el código implementado en la versión local revisada (20 de noviembre de 2026)**. No constituyen una certificación de producción ni una publicación en GitHub.

| Documento | Contenido |
| --- | --- |
| [Especificación técnica](TECHNICAL-SPECIFICATION.es.md) | Resumen único: patrones, módulos, tecnologías y cómo ejecutar el proyecto |
| [Roadmap](ROADMAP.es.md) | Etapas y capacidades futuras, separadas de las funcionalidades actuales |
| [Arquitectura](ARCHITECTURE.es.md) | Microservicios, responsabilidades, dependencias y flujos |
| [Referencia API](API.es.md) | Rutas, autorización, campos y respuestas |
| [Modelo de datos](DATA-MODEL.es.md) | Bases, entidades, relaciones y migraciones |
| [Seguridad](SECURITY.es.md) | JWT, autorización, idempotencia, privacidad y límites actuales |
| [Desarrollo](DEVELOPMENT.es.md) | Requisitos, configuración, ejecución y política de migraciones |
| [Pruebas](TESTING.es.md) | Proyectos xUnit, modalidades, aislamiento y evidencia |
| [Demo para evaluadores](DEMO-ALIGNERR.es.md) | Inicio con un comando, Swagger, prueba funcional y Postman en Docker aislado |
| [Docker](DOCKER.es.md) | Ejecución alternativa con SQL Server propio en contenedores |
| [Publicación GitHub](GITHUB.es.md) | Seguridad, revisión y comandos de primer push |
| [Postman](../postman/README.es.md) | Colección intacta de 35 solicitudes y manejo de variables |

**Alcance actual:** autenticación, personas, empresas, cobros, pagos y abonos. Ventas, inventario, facturación electrónica, aislamiento multiempresa, frontend web son funcionalidades futuras.

**Observación:** CI ahora ejecuta pruebas xUnit no SQL. Se configuró el modo HTTP entre contenedores únicamente para Development Docker con autorización explícita; nunca para producción. Compilación, contenedores y migraciones requieren verificación práctica en el equipo del desarrollador.

- [Aislamiento y migración](AISLAMIENTO.es.md): propiedad por usuario, datos heredados y nuevos endpoints de sesión.
- [Decisiones de arquitectura](DECISIONES-ARQUITECTURA.es.md): microservicios frente a monolito modular.
- [Resiliencia](RESILIENCIA.es.md): fallos actuales, estrategias previstas para despliegue productivo.
