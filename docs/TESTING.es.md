# Pruebas de software

## Resultados de validación local

Corte documental: 3 de diciembre de 2026 (Colombia). Revisión técnica publicada: `9a35d67721c41aceba2f04ba815e9d35c1cdd77d` (PR #27). La validación integral local del 2 de diciembre corresponde al código anterior a las últimas correcciones y a su entorno de prueba; no constituye una certificación de producción ni una repetición integral sobre el último commit.

| Suite | Ejecuciones aprobadas |
|---|---:|
| xUnit sin SQL (Auth 260, Clientes 130, Cobros 146) | 536 |
| SQL Server real (Auth 20, Clientes 8, Cobros 14) | 42 |
| Vitest 4.1.12 (106 archivos) | 384 |
| Playwright con API sintética | 6 |
| Playwright con APIs reales aisladas | 4 |
| **Total de validación integral local** | **972** |

Backend: 578/578, cero fallidas y cero no ejecutadas; navegador real: 4/4, cero fallidas, omitidas o inestables. El resumen de navegador sintético no desglosa omisiones. Compilación y lint del candidato aprobados. 65 comprobaciones estructurales OpenAPI sin incidencias (no equivalencia semántica completa) y 61 controles del instalador aprobados (no equivalen a una instalación limpia nueva). Las cifras son resultados registrados, no un conteo de casos únicos.

### Regresión específica posterior

El 2 de diciembre se registraron 29/29 ejecuciones xUnit seleccionadas (incluidas SQL reales de concurrencia y rollback) y 7/7 Vitest, sin fallos ni omisiones, por la auditoría transaccional del consumo de códigos MFA y la compilación Angular de producción en CI. SDK 10.0.401, Node 26.13.1, restore, formato y build de producción aprobados. Las 36 ejecuciones no se suman a las 972 como casos únicos. No hubo cambios de dependencias ni migraciones en esta intervención.

### Cobertura medida en la validación integral local

| Componente | Líneas funcionales |
|---|---:|
| Auth | 3.697/5.495 (67,28 %) |
| Clientes | 1.124/1.549 (72,56 %) |
| Cobros | 1.147/1.671 (68,64 %) |
| Angular | 57,12 % |

Backend: unión de líneas únicas (ensamblado, archivo relativo, línea) de xUnit y SQL, excluyendo migraciones y archivos generados identificados. Vitest V8: sentencias 49,42 %, ramas 52,57 %, funciones 53,60 %. No se infiere unión de ramas backend, no se suman porcentajes entre proyectos y no se impone un nuevo umbral. No se volvió a medir cobertura después de las regresiones específicas posteriores.

### Verificaciones complementarias

- Postman: validación manual de 112 solicitudes aplicables, 3 no aplicables por MFA Global ya configurado; sin informe Runner. Consulta la [guía vigente](../postman/TESTING-GUIDE.es.md). No repetir casos aprobados sin un cambio relevante.
- Migraciones: Auth 20, Clientes 8 y Cobros 10 (38 en total). Validadas en bases aisladas y en Validación; en Original el propietario aportó el informe del 2 de diciembre: cuatro migraciones aplicadas, transacción confirmada, tres respaldos SQL verificados y respaldo MFA, sin documentos inválidos/duplicados ni importes incompatibles detectados. Arranque, login y vistas de Original confirmados por el propietario. No equivale a una nueva ejecución de toda la suite.
- Seguridad: 24 mediciones locales de rechazo genérico (dispersión de medianas 4,59 ms, no certificación de tiempo constante); TOTP concurrente 200/401 y una sesión; 134 líneas activas de log examinadas sin coincidencias de credenciales sintéticas. Rechazo atómico de datos incompatibles comprobado en pruebas aisladas.
- Recuperación: SMTP local con correo recibido, token de uso único, revocación y nueva contraseña; expiración de 30 minutos respaldada por prueba histórica. STARTTLS y proveedor externo no probados; correo externo aplazado.
- HTTPS local con certificado efímero validado, cookies Secure/HttpOnly/SameSite Strict y revocación. Restauración de tres respaldos SQL, CHECKDB, conteos y MFA mediante DPAPI con la misma cuenta Windows en bases aisladas; no acredita restauración entre equipos ni producción.
- Transición HS256/Dual/Final, refresh y revocación comprobadas en las tres APIs aisladas; activación real de RS256 diferida.
- Auditorías locales del 2 de diciembre: npm y NuGet sin vulnerabilidades conocidas reportadas (735 dependencias npm y 7 proyectos .NET, incluidas transitivas NuGet con restore bloqueado). No garantiza ausencia de vulnerabilidades desconocidas.
- Revisión independiente finalizada: de los 19 hallazgos examinados en la tercera revisión, 12 corregidos completamente, 6 conservados por decisión expresa, 1 no verificable (instalación limpia) y 0 incompletos, defectos o regresiones detectados dentro de ese alcance. Claude realizó análisis estático de un ZIP anterior al PR #27, no ejecutó pruebas. No se reauditaron los otros 71 hallazgos en esa revisión.

### GitHub Actions de la revisión publicada

Tras el merge del PR #27 se verificaron los resultados del commit indicado: [Backend CI](https://github.com/danny10/Orqelith/actions/runs/47034779283), [Frontend CI](https://github.com/danny10/Orqelith/actions/runs/47034779280) y [Security](https://github.com/danny10/Orqelith/actions/runs/47034779330). Cuatro jobs aprobados, cero fallidos y dos omitidos (CodeQL C# y JS/TS). Compilación Release, xUnit sin SQL, integración SQL aislada, auditoría NuGet, formato, ESLint, build Angular de producción, Vitest, auditoría npm, OpenAPI y Gitleaks: pasos aprobados. No se atribuyen a esta CI las 972 ejecuciones locales ni un recuento nuevo no comprobado.

La instalación limpia previa fue confirmada por el propietario; no se repitió sobre el PR #27 por decisión expresa. Docker real, SMTP externo, RS256 activo, publicador Outbox, SignalR distribuido, eliminación automática de registros y despliegue/CD productivo siguen diferidos. Las evidencias privadas se conservan fuera del repositorio; no publicar logs sensibles, secretos ni bases. No se afirma certificación productiva.

## Reproducción de pruebas y alcance

Ejecutar únicamente escenarios pertinentes en entornos autorizados. Para consolidar cobertura: `node scripts/consolidate-coverage.mjs <directorio-evidencia> <informe-nuevo.json>` (seis carpetas proyecto/modo con Cobertura y `vitest.log`). E2E real usa cuentas sintéticas y bases SQL temporales aisladas, nunca bases existentes. `scripts/TEST_LOCAL_SETUP.ps1` comprueba contratos del instalador sin reinstalar. No repetir suites ni instalación limpia sin un cambio que lo justifique.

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

Consulta la [guía Postman](../postman/TESTING-GUIDE.es.md) y el [índice de solicitudes](../postman/TESTING-GUIDE.es.md). Reproduce solo los escenarios necesarios con datos ficticios y bases aisladas.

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

Verifica conflictos de personas, empresas, cobros y membresías; versiones ausentes o antiguas, ABA, lotes duplicados, transacciones, auditoría y revocación. Un pago concurrente puede invalidar la edición del cobro. Comprueba que no se guardan cambios parciales ni se reintenta con una versión nueva automáticamente. Utiliza [Postman](../postman/TESTING-GUIDE.es.md) y los tests SQL aislados.

Las pruebas reales de navegador requieren APIs y bases temporales aisladas; usar `playwright.real.config.ts` exclusivamente con el entorno aislado confirmado. Consulta los resultados registrados; la ejecución real de navegador es una comprobación separada.
