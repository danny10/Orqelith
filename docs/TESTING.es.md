# Pruebas de software

## Resultados de validación local

Corte: 2 de diciembre de 2026 (Colombia). Validación local de TRAMAVIREL; no certificación de producción. Los resultados corresponden a dos revisiones técnicas identificadas por el SHA-256 del inventario canónico de 899 archivos (no a un commit Git):

- Fase 3, anterior a PF-04/AF-01: `f05ea135b7cd488ee219ae35299b672f9bd51673a0005d0fe580853e41242b58`.
- Tras PF-04/AF-01: `956e6786659b804412915318ab40fb1f986dfd87a412f4c0fd1cc7d1686cb24c`. La consolidación exclusivamente documental posterior no altera el código ejecutable de esta revisión.

| Suite de fase 3 | Aprobadas |
|---|---:|
| xUnit sin SQL (Auth 260, Clientes 130, Cobros 146) | 536 |
| SQL Server real (Auth 20, Clientes 8, Cobros 14) | 42 |
| Vitest 4.1.12 (106 archivos) | 384 |
| Playwright con API sintética | 6 |
| Playwright con APIs reales aisladas | 4 |
| **Total de fase 3** | **972** |

Fuente: `RESULTADO_REANUDADO_380987d0.json` y `vitest.log`. Backend: 578/578, cero fallidas y cero no ejecutadas; navegador real: 4/4, cero fallidas, omitidas o flaky. El resumen de navegador sintético no desglosa omisiones. Build y lint del candidato aprobados. Se verificaron 65 contratos estructurales OpenAPI sin incidencias (no equivalencia semántica completa) y 61 controles contractuales de instalación (no instalación limpia nueva). No sumar fases, controles, solicitudes Postman ni repeticiones como casos únicos.

### Regresión específica posterior: PF-04 y AF-01

`RESULTADO_PF04_AF01.json` (2026-12-02, 20:02 UTC): 29/29 xUnit seleccionadas, incluidas SQL reales de concurrencia y rollback; 7/7 Vitest; cero fallos y cero omitidas. SDK 10.0.401, Node 26.13.1, restauración, formato y build Angular de producción aprobados. Se aplicaron 11/11 archivos y se verificaron 899/899 hashes finales. Estas 36 ejecuciones se registran por separado: **no son 36 pruebas únicas adicionales ni una nueva ejecución integral de las 972**. El workflow frontend exige ahora `npm run build -- --configuration production`; GitHub Actions remoto de esta revisión sigue sin ejecutarse. No se modificaron dependencias ni migraciones en PF-04/AF-01.

### Cobertura medida en fase 3

| Componente | Líneas funcionales |
|---|---:|
| Auth | 3.697/5.495 (67,28 %) |
| Clientes | 1.124/1.549 (72,56 %) |
| Cobros | 1.147/1.671 (68,64 %) |
| Angular | 57,12 % |

Backend: unión de líneas únicas (ensamblado, archivo relativo, línea) de xUnit y SQL, excluyendo migraciones y archivos generados identificados. Vitest V8: sentencias 49,42 %, ramas 52,57 %, funciones 53,60 %. No se infiere unión de ramas backend, no se suman porcentajes entre proyectos y no se impone un nuevo umbral. No se volvió a medir cobertura tras PF-04/AF-01.

### Verificaciones complementarias

- Postman vigente: 115 solicitudes, 22 carpetas y 105 variables de ejemplo; 112 aprobadas manualmente, 3 no aplicables por MFA Global ya configurado. Validación manual aceptada por el propietario, sin informe Runner. No ejecutar toda la colección automáticamente ni repetir casos aprobados sin motivo.
- Migraciones: Auth 20, Clientes 8, Cobros 10 (38 total), verificadas en Validación según registro previo y en bases temporales según los informes. PF-07 verificó rechazo atómico de datos incompatibles; no incorpora un preflight nuevo.
- PF-01: 24 mediciones locales, dispersión de medianas 4,59 ms; mensajes genéricos, no certificación de tiempo constante. PF-02: TOTP concurrente 200/401 y una sesión. PF-05: 134 líneas activas examinadas sin coincidencias de credenciales sintéticas; no certifica logs externos.
- PF-03: recuperación por SMTP local con correo recibido, token de uso único, revocación de sesión y nueva contraseña; expiración 30 min respaldada por prueba histórica. No se probó STARTTLS ni proveedor externo. Correo externo aplazado; no es requisito de instalación ni del MFA.
- PF-06: HTTPS local con certificado efímero validado, cookies Secure/HttpOnly/SameSite Strict y revocación. PF-08: restauración de tres respaldos SQL, CHECKDB, conteos y MFA con DPAPI de la misma cuenta Windows. No acredita otro equipo, producción o proxy externo.
- PF-09: transición HS256/Dual/Final aislada, renovación y revocación en tres APIs; activación RS256 real aplazada.
- SE-17: informes npm/NuGet del 2 de diciembre, cero vulnerabilidades conocidas reportadas (735 dependencias npm y 7 proyectos .NET; NuGet incluyó transitivas, restauración en modo bloqueado). Los manifiestos de dependencias no cambiaron en PF-04/AF-01. No es garantía de ausencia de vulnerabilidades desconocidas ni sustituye auditorías futuras.

Fuentes privadas adicionales: `RESULTADO_PF01_PF05_PF11.json`, `RESULTADO_PF02_PF03_PF06_PF07_PF08.json`, `TRAMAVIREL_NPM_Audit.json` y el informe NuGet corregido. Se conserva la evidencia fuera del repositorio; no se publican logs, secretos, bases ni rutas personales. Revisión independiente de los 19 parciales pendiente (sobre la fase 3); Docker, SMTP externo, activación RS256 real, publicador Outbox, SignalR distribuido, eliminación automática de registros y despliegue productivo/CD diferidos. No hay certificación de rendimiento o seguridad de producción.

## Reproducción y alcance de las pruebas

Las tres fases anteriores tuvieron ejecuciones independientes; no deben sumarse. Para consolidar cobertura: `node scripts/consolidate-coverage.mjs <directorio-evidencia> <informe-nuevo.json>` (seis carpetas por proyecto/modo con Cobertura y `vitest.log`). E2E real usa cuentas y bases SQL temporales aisladas; no usar bases existentes. No repetir las suites sin un cambio relevante. `scripts/TEST_LOCAL_SETUP.ps1` comprueba contratos del instalador sin reinstalar; la instalación limpia desde el repositorio actualizado debe validarse tras su integración autorizada.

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

GitHub Actions conserva el job `verify` para restore, build Release y pruebas xUnit con `Category!=SqlServer`. El job separado `sql-integration` se activa automáticamente en `push` y `pull_request`; en `workflow_dispatch` requiere seleccionar `sql_tests=true`. Usa SQL Server 2022 Developer descartable en el runner, sin conexión a las bases de trabajo.

## Integración SQL: ejecución local con habilitación explícita

Las pruebas de integración de Clientes y Cobros crean el esquema temporal con `MigrateAsync()` en lugar de `EnsureCreatedAsync()`. Comprueban que el modelo no tenga cambios pendientes, que haya migraciones registradas, que no queden migraciones pendientes y que el historial aplicado coincida con las migraciones disponibles. También se incluyen verificaciones de actualización y reversión de migraciones. La ejecución es explícita y aislada.

Las pruebas usan `[Trait("Category", "SqlServer")]` y atributos especiales que las omiten salvo `ORQELITH_ENABLE_SQL_TESTS=1`. Requieren `ORQELITH_TEST_SQL_CONNECTION` apuntando a una instancia **local controlada**. Generan bases temporales con prefijos `OrqelithAuthTests_*`, `OrqelithClientesTests_*` o `OrqelithCobrosTests_*` y las eliminan al finalizar.

**Advertencia:** esas pruebas crean y eliminan bases de datos. No ejecutarlas sobre bases de trabajo, datos de terceros, servidores productivos ni remotos. Revisar primero la clase de prueba y los permisos de la conexión.

Ejemplo ilustrativo **solo tras verificar independientemente la instancia de pruebas**:

```powershell
$env:ORQELITH_ENABLE_SQL_TESTS = '1'
# Definir ORQELITH_TEST_SQL_CONNECTION en privado para una instancia de pruebas local.
dotnet test Orqelith.sln --filter "Category=SqlServer"
```

Limpiar variables de entorno después. No incluir contraseñas en ejemplos o capturas. Para afirmar resultados nuevos, conservar comando, fecha, entorno y resumen real de ejecución.

## Frontend y comprobaciones estáticas

Desde la carpeta `frontend`, con las dependencias instaladas según la [guía de instalación](SETUP.es.md):

```powershell
npm.cmd run format:check
npm.cmd run lint
npm.cmd run build -- --configuration production
npm.cmd test
npm.cmd test -- --coverage
```

## Pruebas funcionales y de integración

Consulta la [guía Postman](POSTMAN.es.md) y el [índice de solicitudes](../postman/TESTING-GUIDE.es.md). Reproduce solo los escenarios necesarios con datos ficticios y bases aisladas.

La verificación de una instalación local incluye creación de bases, migraciones, arranque de las tres APIs y Angular, endpoints de salud y configuración del Administrador Global con MFA. Sigue los pasos de [instalación](SETUP.es.md).

## Integración continua

GitHub Actions ejecuta controles de compilación, formato, pruebas automatizadas, auditorías de dependencias y detección de secretos. Consulta las ejecuciones asociadas al commit que se esté verificando. El job `sql-integration` usa credenciales aleatorias de la ejecución, acceso por loopback, comprobación de disponibilidad y bases temporales. Exige TRX válido con pruebas aprobadas, sin fallos ni omitidas, en cada uno de los tres proyectos. El contenedor y sus volúmenes anónimos se retiran al terminar; la evidencia se conserva como artefacto durante 14 días. En ejecución local sigue siendo necesario habilitar SQL explícitamente. Un job omitido no equivale a una prueba aprobada. La ejecución real de CI debe comprobarse después de integrar el workflow autorizado.

## Registro de pruebas

Para cada ejecución registra la revisión de código, entorno, comandos y resultados reales en el registro técnico de validación. No repitas escrituras financieras a ciegas ni publiques secretos. La validación local no equivale a una certificación de producción.

## Índices y verificación SQL

## ¿Hay índices?
Sí. EF Core e Identity configuran índices de identidad y refresh tokens. `Persona` incorpora dos índices únicos filtrados por `ORGANIZACION_ID IS NOT NULL`: `IX_Persona_ORG_DOCUMENTO` sobre `(ORGANIZACION_ID, TIPO_DOCUMENTO, NUMERO_DOCUMENTO)` y `IX_Persona_ORG_DOCUMENTO_NORMALIZADO` sobre `(ORGANIZACION_ID, TIPO_DOCUMENTO, DOCUMENTO_NORMALIZADO)`. La columna calculada persistida `DOCUMENTO_NORMALIZADO` elimina espacios, puntos y guiones y convierte a mayúsculas para CC, CE, PPT, DNI, CURP y NIT; para otros tipos conserva el número original. `CK_Persona_DOCUMENTO_NORMALIZADO` exige de 1 a 30 caracteres ASCII alfanuméricos en mayúsculas para los tipos normalizados. Consulta [modelo de datos](DATA-MODEL.es.md). `Pago` e `IdempotencyRecord` incorporan índices únicos por `(ORGANIZACION_ID, USUARIO_ID, CLAVE...)`; el historial de pagos usa `(COBRO_ID, FECHA_CREACION_UTC)`. `Cobro` cuenta con índices individuales para `PERSONA_ID` y `USUARIO_ID`. `Membresia` tiene índice por `USUARIO_ID` y clave primaria `(ORGANIZACION_ID, USUARIO_ID)`.

Estos índices son **una base válida**, no garantía de rendimiento: la base de datos elige los planes según volumen, estadísticas, distribución y parámetros. No se añaden índices arbitrarios por apariencia profesional.

## Verificar índices reales en SSMS
Ejecutar `scripts/DIAGNOSTICAR_INDICES_SQL.sql` contra una copia local de prueba; es **solo lectura**. Para consultas lentas, capturar planes de ejecución reales y evaluar índices compuestos que comiencen por `ORGANIZACION_ID` según filtros y ordenaciones. Prestar atención a `AuditoriaOperaciones`, listados `Persona`, `Cobro` y `Pago`.

## Pruebas SQL ya implementadas
Por seguridad las pruebas SQL están desactivadas hasta pasar `-Run`. Requieren SQL Server local con Windows Authentication y permisos `CREATE DATABASE`/`DROP DATABASE`. Generan nombres aleatorios de bases de prueba, no utilizan ni deben eliminar las bases `Orqelith*Db`.

```powershell
dotnet restore Orqelith.sln
powershell -ExecutionPolicy Bypass -File .\scripts\EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1 -Run
```

Para validar la **historia de migraciones** (independiente de la creación directa de esquemas):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\VALIDAR_MIGRACIONES_SQL_AISLADAS.ps1 -Run
```

Este segundo script genera tres nuevas bases con sufijo aleatorio, aplica migraciones EF y las deja disponibles para inspección. **No las borra automáticamente**. Identifica y elimina únicamente las bases temporales generadas después de revisar el resultado; nunca bases de trabajo.

## Cobertura adicional sugerida
- Comparar el esquema generado por `EnsureCreated` frente a las migraciones y medir índices reales.
- Escenarios concurrentes (abono simultáneo, misma idempotency key en dos solicitudes).
- Aislamiento en UPDATE y DELETE, SQL de auditoría, transacciones con fallos simulados.
- Medir rendimiento usando datos sintéticos, `SET STATISTICS IO/TIME` y planes reales, antes de nuevas migraciones de índices.

Los comandos permiten reproducir las verificaciones en Windows; los resultados registrados se indican al inicio.

## Escenarios de concurrencia

Verifica conflictos de personas, empresas, cobros y membresías; versiones ausentes o antiguas, ABA, lotes duplicados, transacciones, auditoría y revocación. Un pago concurrente puede invalidar la edición del cobro. Comprueba que no se guardan cambios parciales ni se reintenta con una versión nueva automáticamente. Utiliza [Postman](POSTMAN.es.md) y los tests SQL aislados.

Las pruebas reales de navegador requieren APIs y bases temporales aisladas; usar `playwright.real.config.ts` exclusivamente con el entorno aislado confirmado. Consulta los resultados registrados; la ejecución real de navegador es una comprobación separada.
