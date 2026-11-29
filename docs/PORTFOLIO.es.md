# Presentación técnica del portafolio — Tramavirel

[English](PORTFOLIO.md) · [Índice](INDEX.es.md)

## Qué es

Backend personal de una futura plataforma de gestión de negocios. El foco actual es demostrar decisiones de ingeniería backend, no aparentar un SaaS finalizado.

## Qué puede revisar un evaluador

1. **Separación de microservicios:** Auth, Clientes y Cobros con bases independientes; integración HTTP de Cobros a Clientes.
2. **Seguridad:** Identity, JWT, refresh token rotativo, MFA por cuenta, sesiones revocables y políticas de permisos.
3. **Aislamiento multiempresa:** organización seleccionada en JWT y restricciones de acceso; casos negativos en Postman.
4. **Integridad financiera:** transacciones en abonos/pagos, límites de sobrepago, idempotencia y cálculo de saldos.
5. **Calidad y operación:** EF Core/migraciones, logging, manejo uniforme de errores, xUnit, Swagger y CI de pruebas no-SQL.

## Recorrido recomendado de revisión

`README.es.md` → `docs/ARCHITECTURE.es.md` → instalación limpia → Swagger de las tres APIs → Postman carpetas 00–05 → casos 07–08 → código de Auth/Clientes/Cobros → roadmap.

## Transparencia

Proyecto propio en desarrollo asistido por herramientas de IA, con decisiones y validaciones técnicas del desarrollador. El uso de herramientas de asistencia no convierte un proyecto de terceros en propio. Las funciones no terminadas y las pruebas aún pendientes se indican expresamente.

La identidad comercial es Tramavirel (antes Orqelith). El proyecto utiliza asistencia de IA para código, pruebas, documentación y diseño gráfico, y auditoría asistida; describir la participación real en la presentación profesional. No se afirma registro de propiedad intelectual ni certificación productiva. [Identidad y alcance](IDENTITY.es.md).
