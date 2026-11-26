> **Estado vigente (25/11/2026):** [Aceptación técnica y checklist de producción](ACCEPTANCE-2026-11-25.es.md). 225/225 pruebas automatizadas, cero fallidas u omitidas; auditorías NuGet/npm previas sin vulnerabilidades detectadas (antes del ajuste refresh). Este corte sustituye cifras y pendientes históricos contradictorios.

> **Actualización de seguridad vigente:** [Guía de seguridad y aceptación](SECURITY-HARDENING.es.md). Incluye rate limit general, CSP, recuperación de 30 min, confirmación de correo de 24 h, migración de secretos MFA, Gitleaks, CodeQL y evidencia CI. Las instrucciones anteriores que contradigan esta guía quedan sustituidas.

# Pruebas automatizadas

## Proyectos presentes

La solución incluye tres proyectos xUnit:

- `tests/OrqelithAuth.Tests`: servicio de autenticación, JWT, atributos de permisos y concurrencia de refresh en SQL aislado.
- `tests/OrqelithClientes.Tests`: reglas de persona/empresa, validación DTO y autorización.
- `tests/OrqelithCobros.Tests`: servicios de cobros/pagos, acceso por propietario, cliente HTTP de Clientes, saldo y concurrencia SQL.


## Pruebas no SQL

Desde la raíz:

```powershell
dotnet test Orqelith.sln --filter "Category!=SqlServer"
```

GitHub Actions ejecuta restore, build Release y pruebas xUnit no SQL con `Category!=SqlServer`. Las pruebas SQL requieren activación explícita y una instancia local, por lo que no se ejecutan en este workflow.

## Integración SQL: habilitación explícita

Las pruebas usan `[Trait("Category", "SqlServer")]` y atributos especiales que las omiten salvo `ORQELITH_ENABLE_SQL_TESTS=1`. Requieren `ORQELITH_TEST_SQL_CONNECTION` apuntando a una instancia **local controlada**. Generan bases temporales con prefijos `OrqelithAuthTests_*` o `OrqelithCobrosTests_*` y las eliminan al finalizar.

**Advertencia:** esas pruebas crean y eliminan bases de datos. No ejecutarlas sobre bases de trabajo, datos de terceros, servidores productivos ni remotos. Revisar primero la clase de prueba y los permisos de la conexión.

Ejemplo ilustrativo **solo tras verificar independientemente la instancia de pruebas**:

```powershell
$env:ORQELITH_ENABLE_SQL_TESTS = '1'
# Definir ORQELITH_TEST_SQL_CONNECTION en privado para una instancia de pruebas local.
dotnet test Orqelith.sln --filter "Category=SqlServer"
```

Limpiar variables de entorno después. No incluir contraseñas en ejemplos o capturas. Para afirmar resultados nuevos, conservar comando, fecha, entorno y resumen real de ejecución.

## Última ejecución completa

173 pruebas xUnit y 52 Vitest aprobadas (225/225), incluyendo SQL aislado sin omisiones. Ver [resultados exactos y alcance](ACCEPTANCE-2026-11-25.es.md). El script de la entrega 25/11 `VALIDAR_CAMBIOS.ps1` produce tres TRX en TestResults; no se incluye como script permanente del repositorio salvo decisión posterior. Para Angular: `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test`. Revisar auditorías `dotnet list Orqelith.sln package --vulnerable --include-transitive` y `npm.cmd audit` desde frontend.
