# Especificación técnica — Orqelith Backend

[English](TECHNICAL-SPECIFICATION.md) · [Índice técnico](README.es.md) · [Demo Docker](DEMO-ALIGNERR.es.md) · [Roadmap](ROADMAP.es.md)

> **Estado del documento:** describe la versión de código fuente preparada para GitHub, no una instalación certificada de producción. La especificación del comportamiento existente se basa en los proyectos y documentación incluidos en este repositorio. Las futuras funcionalidades están marcadas como pendientes.

## 1. Objetivo y alcance

Orqelith es una plataforma de gestión empresarial en desarrollo. La versión actual implementa **autenticación, usuarios/roles, clientes naturales y empresas, cobros, pagos, abonos, saldos e historial**. Se orienta a servicios e independientes y utiliza pesos colombianos en los escenarios de Postman. No incluye todavía ventas, inventario, emisión electrónica de facturas, frontend web ni aplicación web.

## 2. Arquitectura y tecnologías

| Componente | Responsabilidad | Persistencia |
| --- | --- | --- |
| `OrqelithAuth` | Registro/login, Identity, JWT, Refresh Tokens, usuarios y roles | `OrqelithAuthDb` |
| `OrqelithClientes` | Personas naturales, jurídicas y datos de empresa | `OrqelithClientesDb` |
| `OrqelithCobros` | Cobros, saldos, pagos, abonos, historial e idempotencia | `OrqelithCobrosDb` |
| `OrqelithCommon` | Seguridad JWT, DTO comunes, middleware y contratos transversales | Sin base propia |

- **Plataforma:** .NET 10, C#, ASP.NET Core Web API, SQL Server 2022, EF Core 10, ASP.NET Core Identity.
- **Documentación y operación:** Swagger/OpenAPI, Serilog, GitHub Actions, Postman, Docker Compose opcional.
- **Pruebas:** xUnit, con separación explícita entre pruebas sin SQL y pruebas SQL aisladas.
- **Despliegue:** no existe servidor público ni base de datos remota obligatoria; el desarrollo habitual se realiza en SQL Server local.

## 3. Patrones de diseño y organización

La solución aplica **microservicios separados por responsabilidad**, **arquitectura modular por dominio**, **inyección de dependencias**, **Service Layer**, **Repository Pattern**, **DTO** y **Mapper**. No se presenta como implementación íntegra de una arquitectura hexagonal o Clean Architecture estricta.

```text
Orqelith/
├── Orqelith.sln
├── OrqelithAuth/
│   ├── Core/                          # DbContext y modelo Identity
│   ├── Modules/Auth/                  # Controlador, DTO, repositorio y servicio
│   ├── Modules/Users/                 # Usuarios
│   ├── Modules/Roles/                 # Roles
│   ├── Migrations/
│   └── Program.cs
├── OrqelithClientes/
│   ├── Core/
│   ├── Modules/Personas/
│   ├── Modules/Empresas/
│   ├── Migrations/
│   └── Program.cs
├── OrqelithCobros/
│   ├── Core/
│   ├── Integrations/                  # Cliente HTTP para Clientes
│   ├── Modules/Cobros/
│   ├── Modules/Pagos/
│   ├── Migrations/
│   └── Program.cs
├── OrqelithCommon/                    # Código transversal compartido
├── tests/                             # Tres proyectos xUnit
├── docs/                              # Especificación, referencia y guías
├── postman/                           # Colección de 35 solicitudes
├── scripts/                            # Verificación y utilidades
├── .github/workflows/ci.yml
└── docker-compose.yml                 # Alternativa local opcional
```

Responsabilidades por capa:

1. **Controller:** rutas HTTP, autenticación/autorización y coordinación de llamadas.
2. **Service:** casos de uso y reglas de negocio, como saldo e idempotencia.
3. **Repository:** lectura y persistencia mediante EF Core.
4. **Entities / DbContext:** modelos relacionales, propiedades, relaciones y configuración de tablas/columnas.
5. **DTO / Mapper:** contratos de entrada/salida y transformación entre entidades y respuestas.
6. **Common:** extensiones, seguridad y middleware reutilizables.

Las carpetas exactas varían por módulo; los controladores no siempre están en una subcarpeta `Controllers`. Para navegación detallada: [Arquitectura](ARCHITECTURE.es.md), [API](API.es.md) y [Datos](DATA-MODEL.es.md).

## 4. Comunicación y reglas de negocio

- Cada API es dueña de su `DbContext` y de su SQL Server lógico (tres bases independientes); **no existe una transacción distribuida entre servicios**.
- Cobros consulta Personas mediante **HTTP con `IHttpClientFactory`**, reenviando el JWT del usuario; no consulta directamente `OrqelithClientesDb`.
- Auth registra usuarios con ASP.NET Core Identity, JWT y refresh tokens con rotación. La firma JWT se configura de forma coherente en los tres servicios; los secretos no van a Git.
- Para crear cobros, los pagos/abonos usan encabezados `Idempotency-Key`, controles de acceso, comprobación de saldos y transacciones SQL locales según el caso de uso.
- Las migraciones usan EF Core y **se aplican manualmente**, nunca al arrancar la API.
- Las personas y empresas están aisladas por `PROPIETARIO_USUARIO_ID` (usuario del JWT); no existe todavía membresía por organización. `Administrador` global puede consultar y modificar registros de otros usuarios; otros roles no pueden hacerlo. Los registros heredados sin propietario requieren asignación verificada.

## 5. Requisitos para correr el proyecto en tu equipo

| Necesitas | Propósito |
| --- | --- |
| SDK .NET 10 | Restaurar, compilar y ejecutar las APIs |
| SQL Server local (2022 o compatible) | Alojar las tres bases de Orqelith |
| Visual Studio compatible o tres consolas | Arrancar las tres APIs |
| Acceso privado a configuración local | Definir cadenas de conexión y clave JWT |
| Postman (opcional) | Ejecutar los escenarios HTTP |
| Docker (opcional) | Entorno SQL aislado alternativo, no es obligatorio |

**Requisito de seguridad:** mantener intactas las conexiones existentes de SSMS que pertenezcan a otros proyectos. Usar una conexión independiente para Orqelith. No compartir ni versionar contraseñas, tokens, `appsettings.Development.json` ni `.env`.

## 6. Ejecución en SQL Server local (ruta principal)

1. Obtener el código fuente y abrir `Orqelith.sln` en Visual Studio, o situarse en la carpeta raíz desde PowerShell.
2. Comprobar que SQL Server está instalado y que `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb` existen en la **instancia de Orqelith**. Si ya tienen migraciones aplicadas, **no es necesario repetirlas**.
3. Configurar las variables privadas de cada API, sin publicar sus valores:

   | Servicio | Cadena de conexión |
   | --- | --- |
   | Auth | `AUTH_DB_CONNECTION_STRING` |
   | Clientes | `CLIENTES_DB_CONNECTION_STRING` |
   | Cobros | `COBROS_DB_CONNECTION_STRING` |

   Cada una puede usar alternativamente `ConnectionStrings:DefaultConnection` en una configuración local privada. Las tres APIs necesitan valores compatibles de `Jwt__Issuer`, `Jwt__Audience`, `Jwt__Key`. Cobros necesita `Services__ClientesBaseUrl=http://localhost:5102/` para desarrollo local.
4. Restaurar la solución:

   ```powershell
   dotnet restore Orqelith.sln
   ```

5. **Solo si estás preparando bases nuevas o faltan migraciones**, después de revisar a qué instancia apuntan las variables, ejecutar manualmente:

   ```powershell
   dotnet tool restore
   dotnet ef database update --project ./OrqelithAuth --startup-project ./OrqelithAuth --context AuthDbContext
   dotnet ef database update --project ./OrqelithClientes --startup-project ./OrqelithClientes --context ClientesDbContext
   dotnet ef database update --project ./OrqelithCobros --startup-project ./OrqelithCobros --context CobrosDbContext
   ```

   Los `DbContextFactory` contienen un destino local predeterminado. **Nunca ejecutar migraciones sin confirmar primero el servidor y la base de destino.** Para detalles: [Modelo de datos](DATA-MODEL.es.md).
6. Iniciar el perfil múltiple `Orqelith.sln` de Visual Studio, o abrir tres terminales y ejecutar uno de estos comandos en cada terminal:

   ```powershell
   dotnet run --project ./OrqelithAuth --launch-profile http
   dotnet run --project ./OrqelithClientes --launch-profile http
   dotnet run --project ./OrqelithCobros --launch-profile http
   ```

7. Comprobar Swagger en `http://localhost:5101/swagger`, `http://localhost:5102/swagger` y `http://localhost:5103/swagger`. Los endpoints `/health` confirman que el proceso responde, no el estado SQL.
8. Importar la colección de [Postman](../postman/README.es.md) y enviar las solicitudes 01–35 en orden, con datos ficticios. Esto **sí** escribirá datos de prueba en la base de desarrollo configurada.

## 7. Verificación y publicación

- Ejecutar `./scripts/VERIFICAR_PUBLICACION.ps1` en PowerShell en un equipo con SDK .NET 10 para restaurar, compilar Release y ejecutar pruebas xUnit no SQL. **No** aplica migraciones.
- El workflow `.github/workflows/ci.yml` hace restauración, compilación y pruebas no SQL sin acceso a SQL Server personal.
- Las pruebas SQL se ejecutan solo cuando se habilitan y en una instancia de prueba aislada; ver [Pruebas](TESTING.es.md).
- Para una demostración en contenedores, seguir [Docker](DOCKER.es.md) (instancia SQL independiente, no la que usa SSMS). Su funcionamiento aún debe comprobarse en un equipo con Docker.
- Antes de hacer el primer `git push`, revisar [Publicación](GITHUB.es.md), el contenido versionado y cualquier secreto.

## 8. Límites conocidos y evolución

Este backend no cuenta todavía con aislamiento de datos por organización, frontend Angular, inventario, ventas ni facturación electrónica. Tampoco se certifica como listo para producción. El plan de ampliación se mantiene en [Roadmap](ROADMAP.es.md).

## Seguridad de datos y decisiones

Para el aislamiento por usuario, migración de datos existentes, sesiones revocables, justificación de microservicios frente a monolito modular y manejo actual de fallos de servicio, consultar [Aislamiento](AISLAMIENTO.es.md), [Decisiones de arquitectura](DECISIONES-ARQUITECTURA.es.md) y [Resiliencia](RESILIENCIA.es.md). Tras actualizar el código, aplicar manualmente las nuevas migraciones de **Auth y Clientes**, en ese orden y exclusivamente en las bases de Orqelith. Iniciar Auth antes de Clientes y Cobros, que lo consultan por `http://localhost:5101/` en Development; en producción usar `Auth__BaseUrl` HTTPS.
