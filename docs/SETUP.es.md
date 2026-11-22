# Instalación y configuración local — Windows

[English](SETUP.md) · [README](../README.es.md)

## Herramientas

| Herramienta | Para qué | Configuración |
| --- | --- | --- |
| .NET 10 SDK | Compilar y ejecutar las APIs; `dotnet-ef` local | `dotnet --info`; `dotnet tool restore` |
| SQL Server 2022 Developer/Express o compatible | Tres bases independientes | Instancia local, servicio iniciado, Windows Authentication y permiso CREATE DATABASE |
| PowerShell 5.1+ | Scripts de setup, bootstrap e inicio | Abrir desde la raíz de la solución |
| SSMS (recomendado) | Inspeccionar exclusivamente Orqelith | Crear una conexión independiente; **no modificar conexiones guardadas de otros sistemas** |
| Postman | Colecciones REST, MFA y casos de seguridad | Importar colección + entorno `*.example.json` |
| Navegador reciente | Swagger y HTML WebSocket local | Chrome/Edge, localhost |
| Git / Visual Studio (opcionales) | Clonar, editar y depurar | Visual Studio con soporte .NET 10 |

## Camino seguro desde cero

1. Utiliza una instancia SQL **local** en la que no existan `OrqelithAuthDb`, `OrqelithClientesDb`, `OrqelithCobrosDb`. La automatización protege nombres pero no reemplaza una copia de seguridad de una instancia compartida.
2. Desde el repositorio:

   ```powershell
   dotnet --info
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\SETUP_WINDOWS.ps1 -SqlServer "localhost"
   ```

   Para `SQLEXPRESS`: `-SqlServer ".\SQLEXPRESS"`. El script rechaza servidores remotos, valida si las tres bases existen, genera la clave JWT **sin mostrarla**, crea ajustes locales ignorados y aplica las migraciones existentes de cada contexto. **Nunca** emplees `-AllowExisting` en un entorno con datos que no desees migrar.
3. Con Auth **detenido**:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\CREAR_ADMIN_GLOBAL_LOCAL.ps1
   ```

   Introduce correo y contraseña fuertes **en el prompt privado**. Solo se crea el primer Global si no hay otro.
4. Arranca las tres APIs:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\INICIAR_LOCAL.ps1
   ```

5. Swagger: `http://localhost:5101/swagger` Auth, `http://localhost:5102/swagger` Clientes, `http://localhost:5103/swagger` Cobros. Salud: `/health`; preparación SQL/dependencias: `/health/ready`.
6. Importa `postman/Orqelith.postman_collection.json` + `postman/Orqelith.postman_environment.example.json`, duplica el entorno en **tu Postman privado** y asigna `adminEmail` / `adminPassword`. Nunca exportes ese entorno real al repositorio.
7. Sigue [POSTMAN](POSTMAN.es.md) y [DEMO](DEMO.es.md).

## Configuración manual (desarrollo avanzado)

En cada API, una copia **privada** de `appsettings.Development.example.json` con nombre `appsettings.Development.json` contiene `ConnectionStrings:DefaultConnection` y `Jwt:Key`. Los tres servicios deben compartir `Jwt:Issuer`, `Jwt:Audience` y la **misma clave criptográfica**; cada API apunta a su propia base. También se admiten variables de entorno `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING`, `COBROS_DB_CONNECTION_STRING` y configuración `Jwt__Key`. **No reutilices contraseñas reales de terceros.**

Las migraciones se aplican manualmente (luego de configurar entorno y restaurar herramienta):

```powershell
dotnet tool restore
dotnet ef database update --project OrqelithAuth --startup-project OrqelithAuth --context AuthDbContext
dotnet ef database update --project OrqelithClientes --startup-project OrqelithClientes --context ClientesDbContext
dotnet ef database update --project OrqelithCobros --startup-project OrqelithCobros --context CobrosDbContext
```

## Verificación y problemas conocidos

- `No se encontró launch profile http`: el repositorio incluye `Properties/launchSettings.json` por API; verifica que se copiaron.
- `401` por falta de contexto: tras login selecciona organización con `POST /api/auth/contexto/{organizacionId}`, usando MFA cuando corresponda.
- `404` de un recurso de otra organización: es un comportamiento correcto del aislamiento, no prueba que no exista globalmente.
- `401` por sesión revocada: vuelve a iniciar sesión y selecciona contexto.
- `Auth no disponible`: clientes/cobros **deniegan** operaciones protegidas si no pueden validar la sesión.
- `SMTP`: no marques las confirmaciones por correo como verificadas hasta instalar Mailpit o SMTP configurado.
- Bases ya existentes: el script de primer arranque se detiene a propósito. No borres ni cambies conexiones de SSMS para resolverlo.

## Docker

`docker-compose.yml` está incluido como opción de infraestructura. **No es la ruta recomendada para el primer arranque del evaluador**: requiere configurar `.env`, inicializar migraciones y bootstrap manualmente; no incluye un onboarding automatizado del administrador.
