# y Gitleaks del código limpio E5 aprobados; original actualizado, 34/34 migraciones y arranque local confirmado. Las cifras anteriores son históricas. CI remoto, historial Git, CodeQL, pruebas SQL aisladas, instalación limpia y producción pendientes.

## Resultados por ejecución

En el commit `a92d7e3` (PR #25), Backend CI, Frontend CI y Security finalizaron correctamente: restore, formato, Release, xUnit sin SQL, build Angular, Vitest, ESLint, auditorías NuGet/npm y Gitleaks. En esa ejecución, SQL integration y CodeQL se omitieron. Los resultados anteriores se conservan como evidencia histórica, sin sumar ejecuciones repetidas.

La validación local del 29/11/2026 registró 551/551 pruebas automatizadas no SQL y 40/40 solicitudes de regresión P01–P03 (12/12 bloques). Las 40 corresponden a clientes, cobros y aislamiento de esa campaña específica, no al total de la colección. Consulta el [acta](VALIDACION-E1-R9.es.md) y la [aceptación anterior](ACCEPTANCE-2026-11-25.es.md).

> **Corte técnico 27/11/2026:** Fase 3 integrada en `main` (`e136197`, PR #10 y #11). Seis correcciones de endurecimiento validadas localmente y publicadas en la rama `fase4/endurecimiento-preproduccion` hasta `62e08ff`; integración final pendiente al redactar este registro. [Cierre técnico de Fase 4](ENDURECIMIENTO-FASE4.es.md). Las cifras anteriores son históricas.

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

**ORQ-AUD-007:** las pruebas de integración de Clientes y Cobros crean el esquema temporal con `MigrateAsync()` en lugar de `EnsureCreatedAsync()`. Comprueban que el modelo no tenga cambios pendientes, que haya migraciones registradas, que no queden migraciones pendientes y que el historial aplicado coincida con las migraciones disponibles. Se conserva la prueba de actualización y reversión de ORQ-AUD-004. Auth y los workflows CI no cambian. La ejecución sigue siendo explícita y aislada.

Las pruebas usan `[Trait("Category", "SqlServer")]` y atributos especiales que las omiten salvo `ORQELITH_ENABLE_SQL_TESTS=1`. Requieren `ORQELITH_TEST_SQL_CONNECTION` apuntando a una instancia **local controlada**. Generan bases temporales con prefijos `OrqelithAuthTests_*`, `OrqelithClientesTests_*` o `OrqelithCobrosTests_*` y las eliminan al finalizar.

**Advertencia:** esas pruebas crean y eliminan bases de datos. No ejecutarlas sobre bases de trabajo, datos de terceros, servidores productivos ni remotos. Revisar primero la clase de prueba y los permisos de la conexión.

Ejemplo ilustrativo **solo tras verificar independientemente la instancia de pruebas**:

```powershell
$env:ORQELITH_ENABLE_SQL_TESTS = '1'
# Definir ORQELITH_TEST_SQL_CONNECTION en privado para una instancia de pruebas local.
dotnet test Orqelith.sln --filter "Category=SqlServer"
```

Limpiar variables de entorno después. No incluir contraseñas en ejemplos o capturas. Para afirmar resultados nuevos, conservar comando, fecha, entorno y resumen real de ejecución.

## Evidencia local — 27/11/2026

| Comprobación | Resultado |
|---|---|
| xUnit sin SQL: Auth / Clientes / Cobros | 170 / 43 / 47 = 260 aprobadas |
| Vitest | 29 archivos; 104 aprobadas |
| Compilaciones | Release .NET y Angular correctas |
| Prettier y ESLint | Correctos |
| Traslado de fuentes a validación | 450/450 hashes coincidentes |

Total: 364 pruebas aprobadas, cero fallidas. El aviso experimental de `localStorage` no impidió el éxito. El 26/11 constan 24/24 pruebas SQL aisladas (15 Auth, 2 Clientes, 7 Cobros), 30 migraciones verificadas y casos manuales 001–109. Son ejecuciones anteriores, no se suman a las 364. Casos 110–112 sin evidencia específica. Ver [aceptación histórica](ACCEPTANCE-2026-11-25.es.md). No repetir por defecto. El CI y escaneo final se confirmaron después; ver cierre a continuación. La auditoría de dependencias y la aceptación local del original fueron satisfactorias. No se afirma producción certificada.

Para desarrollo: `npm.cmd run format:check`, `npm.cmd run lint`, `npm.cmd run build`, `npm.cmd test` en frontend. Las auditorías NuGet/npm se registran por fecha, no se hereda un resultado anterior.

## Evidencia adicional del 27/11/2026

- Restriccion explicita de JWT a HS256: 4/4 pruebas nuevas.
- Regresion focalizada de seguridad: 49/49 aprobadas.
- 368 pruebas aprobadas acumuladas, no en una sola ejecucion.
- Auditorias NuGet y npm: cero vulnerabilidades conocidas detectadas.
- Traslado al original: 386 archivos verificados.
- Migraciones originales: Auth 17/17, Clientes 6/6, Cobros 7/7.
- Aceptacion funcional local del original confirmada.
- Las 49 pruebas de regresion no se suman como casos nuevos.
- CI remoto ejecutado y escaneo definitivo aprobados; controles productivos pendientes.


## Cierre PR #10

> **Corte: 27/11/2026, Fase 3 integrada en `main` mediante PR #10 (`400adab`).** 368 pruebas acumuladas y 49 regresiones focalizadas aprobadas; 30/30 migraciones del original. CI ejecutado aprobado; SQL/CodeQL omitidos. Revisión documental estática; instalación limpia y colección nueva pendientes de ejecución. [Evidencia](TESTING.es.md).
No sumar 49 regresiones a los 368 casos acumulados. Casos manuales 110–112 sin evidencia específica; prueba de restauración SQL, CodeQL omitido, ejecución limpia de Postman y controles de producción pendientes.
