# Orqelith — Backend multiempresa con .NET 10

**Español** · [English](README.md) · [Documentación](docs/INDEX.es.md) · [Guía de demo](docs/DEMO.es.md)

> **Estado:** backend de portafolio en evolución. No es un producto SaaS desplegado ni se afirma que esté certificado para producción. La rama se ha preparado para publicarse **sin secretos locales**; los cambios recientes de la máquina del autor deben sincronizarse y verificarse antes del push.

## ¿Qué es y para quién?

**Orqelith** es el backend de una futura plataforma para **profesionales independientes y pequeñas o medianas empresas** que necesitan gestionar usuarios, organizaciones, clientes, cobros, pagos parciales, saldos e historial. Está pensado para demostrar arquitectura, seguridad e integridad financiera; no incluye todavía una interfaz web comercial.

## ¿Qué hace hoy?

- Identidad con ASP.NET Core Identity: registro, JWT, refresh tokens rotativos, MFA TOTP, sesiones revocables, roles y permisos.
- Organizaciones y membresías, contexto de organización en JWT, aislamiento de datos y auditoría.
- Clientes: personas naturales y empresas cliente, con consultas y listados **POST + JSON** paginados (máximo 100).
- Cobros individuales/empresariales, pagos y abonos, cálculo de saldo, protección de sobrepago, historial, transacciones e idempotencia.
- Señalización en tiempo real mediante **SignalR** (`/hubs/tenant`): notificaciones de cambios a conexiones autorizadas de la organización; validación de sesión al entregar eventos y monitor de revocación. HTML de prueba incluido.
- Swagger, salud de servicios, registro de errores, EF Core y migraciones de tres bases SQL, tests xUnit y colecciones Postman.

**Por desarrollar:** inventario, ventas, facturación, administración ampliada, reportes, correo verificado de extremo a extremo, Angular y aplicación móvil; ver [roadmap](docs/ROADMAP.es.md). No se anuncian como implementados.

## Arquitectura de un vistazo

| Componente | Responsabilidad | Base SQL |
| --- | --- | --- |
| `OrqelithAuth` | Identidad, roles, MFA, permisos, sesiones, organizaciones y auditoría | `OrqelithAuthDb` |
| `OrqelithClientes` | Clientes naturales y empresas | `OrqelithClientesDb` |
| `OrqelithCobros` | Cobros, pagos, abonos, saldos e idempotencia | `OrqelithCobrosDb` |
| `OrqelithCommon` | Contratos y código transversal: JWT, excepciones, aislamiento y SignalR | Sin BD |
| `tests` | Pruebas de Auth, Clientes y Cobros | SQL solo en pruebas expresamente aisladas |

Se utiliza **arquitectura por microservicios y capas** como ejercicio deliberado de límites de dominio, bases independientes y contratos entre servicios. Un monolito modular sería una alternativa más sencilla para una operación pequeña: no afirmamos que microservicios sean universalmente superiores. [Razones, patrones y costes](docs/ARCHITECTURE.es.md).

## Instalación rápida en Windows (sin Docker)

**Requisitos:** Windows con PowerShell 5.1+, **.NET 10 SDK**, **SQL Server 2022 Developer/Express** o SQL Server local compatible (Windows Authentication), permisos para crear 3 bases, **Postman** y navegador. Git y Visual Studio 2022+ son recomendables. No se requiere tocar ninguna conexión guardada de SSMS.

1. Clona o extrae esta carpeta y abre PowerShell desde la raíz donde aparece `Orqelith.sln`.
2. Confirma .NET y SQL local: `dotnet --info` y una conexión mediante SSMS; usa una instancia local dedicada, no tu base de otros proyectos.
3. Prepara las **tres** bases y configuración privada con:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer "localhost"
   ```

   Este script **se detiene si ya existen las bases** y no sobrescribe `appsettings.Development.json`. Para otras instancias locales: `-SqlServer ".\SQLEXPRESS"`. Genera una clave JWT común y aplica migraciones existentes.
4. Con **Auth detenido**, crea una única cuenta Global para este entorno:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
   ```

   Introduce un correo de prueba propio y contraseña fuerte cuando te los solicite. No guardes credenciales en Git.
5. Inicia las tres APIs:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
   ```

6. Abre `http://localhost:5101/swagger` (**Auth**), `:5102/swagger` (**Clientes**) y `:5103/swagger` (**Cobros**). Importa la [colección Postman](postman/Orqelith.postman_collection.json) y el [entorno de ejemplo](postman/Orqelith.postman_environment.example.json); configura tus cuentas localmente.
7. Sigue la [demostración completa](docs/DEMO.es.md): login → MFA → organización/contexto → clientes → cobros/abonos → eventos SignalR.

> **Precaución:** la ruta automática acepta **SQL local con autenticación Windows**. Si ya tienes bases de Orqelith, no ejecutes `SETUP_WINDOWS.ps1` nuevamente sin leer [instalación detallada](docs/SETUP.es.md). Docker existe como alternativa de infraestructura, no se presenta como un primer arranque completamente automatizado.

## Cómo probar

- **REST:** [Postman paso a paso](docs/POSTMAN.es.md): colección principal de **84 solicitudes**, más **17 escenarios de regresión POST** independientes. No necesitas ejecutar escenarios destructivos para probar la demo.
- **WebSockets:** abre `tools/Orqelith_SignalR_Prueba_Visual.html` (solo localhost), selecciona Clientes/Cobros y conecta tres tokens de contexto distintos. Pulsa **Consultar sesión** en Operador; revoca esa sesión con la API y comprueba la desconexión. [Guía SignalR](docs/SIGNALR.es.md).
- **Automatizadas:** `dotnet test Orqelith.sln --filter "Category!=SqlServer"`. Las pruebas SQL aisladas son opcionales y requieren una instancia dedicada. Los resultados históricos comunicados por el autor no equivalen a CI ejecutado para esta exportación.

## Documentación

[Índice](docs/INDEX.es.md) · [Arquitectura](docs/ARCHITECTURE.es.md) · [Funcionalidades](docs/FEATURES.es.md) · [Instalación](docs/SETUP.es.md) · [Uso y Postman](docs/POSTMAN.es.md) · [SignalR](docs/SIGNALR.es.md) · [Seguridad](docs/SECURITY.es.md) · [Modelo de datos](docs/DATA-MODEL.es.md) · [API](docs/API.es.md) · [Pruebas](docs/TESTING.es.md) · [Roadmap](docs/ROADMAP.es.md) · [Demo para evaluadores](docs/DEMO.es.md) · [Preparación GitHub](docs/PUBLISH.es.md) · [Frontend futuro](docs/FRONTEND.es.md).

## Avisos

No publiques `.env`, `appsettings.Development.json`, passwords, JWT, bases `.mdf/.bak`, logs ni entornos Postman reales. La [comprobación de publicación](docs/PUBLISH.es.md) es obligatoria antes de subir el repositorio. La seguridad de producción, correo end-to-end, auditoría NuGet y despliegue público son tareas pendientes.
<!-- ORQELITH-VALIDATION-20261122 -->
## Validacion del backend â€” 22 de noviembre de 2026

En la copia exportada `Orqelith_GitHub`, el autor confirmo una compilacion Release de .NET 10, **81/81 pruebas automatizadas sin SQL**, **8/8 pruebas de integracion SQL Server aisladas** (89/89 en total) y una auditoria NuGet sin vulnerabilidades conocidas reportadas en los origenes configurados. El trabajo `verify` de GitHub Actions **Backend CI** finalizo correctamente para el commit `9a7f5ef`; CI **no ejecuta** las pruebas SQL de integracion. Estos resultados corresponden al entorno y commit verificados y no certifican que el proyecto este listo para produccion.
