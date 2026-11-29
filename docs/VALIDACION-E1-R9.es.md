# E1-R9 — Acta vigente de validación y seguimiento técnico

**Corte local: 29/11/2026 (America/Bogota).** [English](VALIDACION-E1-R9.md) · [Postman](POSTMAN.es.md) · [Pruebas](TESTING.es.md)

## Estado y alcance

El usuario confirmó 12/12 bloques de aceptación funcional, incluidos P01 (15), P02 (21) y P03 (4): 40/40 solicitudes y sus Test Results aprobados. R9 se aprobó en Organizaciones y Usuarios; no constituye un bloque adicional. Se confirmó la conservación de datos y versiones de la persona y del cobro tras P03, y la restauración del estado original de Clientes y Cobros. Las aprobaciones son de los escenarios observados, no de todos los caminos posibles. No repetirlos para cerrar esta entrega.

| Bloque | Resultado |
|---|---|
| Espacio personal | Aprobado: edición, aviso y comparador, selección aplicada y actualización automática observada |
| Checkboxes y radio buttons | Aprobados visualmente en escenarios observados (dos bloques) |
| Estado de cuentas personales | Aprobado; operación ya realizada sin reenvío |
| Aprobación de dos etapas | Aprobado: decisión duplicada bloqueada y segundo responsable distinto |
| Precarga de usuarios | Aprobada: datos persistidos y cancelación sin escritura |
| Operaciones masivas mixtas | Aprobadas: contadores y rechazo por regla empresarial |
| Operaciones masivas sin pendientes | Aprobadas: aviso y refresco sin segunda escritura |
| Aislamiento de permisos Angular | Aprobado: cambio de contexto en escenario observado |
| P01–P03 | Aprobados: tres bloques y 40 solicitudes |
| R9 (adicional) | Clic en zona no interactiva de filas seleccionables en Organizaciones y Usuarios; no modales ni tablas sin checks |

## Evidencia técnica E3

Capturas del usuario en `Desktop\Orqelith_Validacion`: .NET SDK 10.0.401, runtime de tests 10.0.12, Node 26.13.1, npm 11.20.0. Build Release de siete proyectos correcto (11,2 s). xUnit no SQL: Auth 179, Clientes 69, Cobros 81; total 329/329. Prettier y ESLint correctos; builds Angular desarrollo y producción correctos (6,697 y 6,828 s), tamaño inicial de producción 629,98 kB, transferencia estimada 150,39 kB. Vitest 46 archivos y 222/222 pruebas. Total automatizado 551/551. NuGet incluidas transitivas y npm: cero vulnerabilidades reportadas al momento de la ejecución. Advertencia experimental de localStorage no bloqueante.

**Cierre técnico local E3 (29/11/2026):** los dos archivos C# corregidos solo en formato coincidieron con E5 y `dotnet format whitespace --verify-no-changes` devolvió 0. Gitleaks sobre el código limpio E5 (5,58 MB) devolvió 0, sin hallazgos. No se escaneó el historial Git con ese comando. Las 551 pruebas corresponden a la ejecución anterior en validación, no a una nueva ejecución sobre E5.

## Actualización local E6 (29/11/2026)

Según las capturas y confirmación del usuario: respaldo de código con 631/631 archivos inventariados verificados; actualización del original con 532 archivos conservados, 99 reemplazados y 53 incorporados, sin eliminaciones; 684/684 hashes E5 comprobados. Los tres respaldos SQL COPY_ONLY con CHECKSUM pasaron RESTORE VERIFYONLY (no una restauración de prueba). Se aplicaron nueve migraciones pendientes sobre las bases existentes: seis de Auth y tres de concurrencia. Los primeros intentos de concurrencia no se completaron; se aplicó posteriormente el SQL de EF generado para las tres migraciones, con verificaciones previas y transacciones por base. Historial final: Auth 18, Clientes 7, Cobros 9 (34/34). Las cuatro columnas ROW_VERSION de Membresia, Empresa, Persona y Cobro devuelven longitud 8. El usuario confirmó el arranque de backend y frontend originales. No se crearon bases nuevas ni administradores en esta actualización.

**Pendientes:** CI remoto, escaneo del historial Git, CodeQL, dependencias sin uso, pruebas de integración SQL aisladas (excluidas por instrucción del usuario), instalación limpia en otro PC, ejecución de toda la colección Postman, restauración de prueba y despliegue productivo. La revisión de la colección E4 fue estructural; no se repitió. No se ha publicado esta entrega en GitHub. No cerrar ORQ-AUD-002 ni declarar certificación productiva solo por estos resultados.

## Inventario aprobado de Postman

Los códigos y cantidades de aserciones se derivan de la colección E1-R9; la aprobación proviene de la confirmación del usuario, no de una ejecución del asistente.

### P01

| Solicitud | Método | HTTP | Tests |
|---|---|---:|---:|
| 03.01 · Crear persona natural y guardar personaId | POST | 201 | 2/2 |
| 03.02 · Crear empresa cliente y guardar empresaId | POST | 201 | 3/3 |
| 03.03 · Listar personas | POST | 200 | 2/2 |
| 03.04 · Consultar persona | GET | 200 | 3/3 |
| 03.05 · Actualizar persona | PUT | 200 | 3/3 |
| 03.05a · Persona: versión obsoleta | PUT | 409 | 1/1 |
| 03.05b · Persona: falta versión | PUT | 400 | 1/1 |
| 03.05c · Persona: comprobar cambios conservados | GET | 200 | 3/3 |
| 03.06 · Listar empresas cliente | POST | 200 | 3/3 |
| 03.07 · Consultar empresa cliente | GET | 200 | 4/4 |
| 03.08 · Actualizar empresa cliente | PUT | 200 | 5/5 |
| 03.08a · Empresa: versión de Persona obsoleta | PUT | 409 | 1/1 |
| 03.08b · Empresa: versión del detalle obsoleta | PUT | 409 | 1/1 |
| 03.08c · Empresa: falta versión del detalle | PUT | 400 | 1/1 |
| 03.08d · Empresa: comprobar ambas filas conservadas | GET | 200 | 4/4 |

### P02

| Solicitud | Método | HTTP | Tests |
|---|---|---:|---:|
| 04.01 · Crear cobro individual COP 500000 | POST | 201 | 2/2 |
| 04.02 · Consultar cobro | GET | 200 | 1/1 |
| 04.03 · Saldo inicial COP 500000 | GET | 200 | 2/2 |
| 04.04 · Abono COP 200000 | POST | 200 | 2/2 |
| 04.05 · Reintento mismo abono (idempotente) | POST | 200 | 2/2 |
| 04.06 · Saldo restante COP 300000 | GET | 200 | 2/2 |
| 04.07 · Sobrepago: rechazo esperado 409 | POST | 409 | 1/1 |
| 04.08 · Clave idempotente con monto distinto: 409 | POST | 409 | 1/1 |
| 04.09 · Pago total COP 300000 | POST | 200 | 2/2 |
| 04.10 · Saldo final cero | GET | 200 | 2/2 |
| 04.11 · Reintento del pago (idempotencia) | POST | 200 | 2/2 |
| 04.12 · Historial: dos movimientos | POST | 200 | 3/3 |
| 04.13 · Intento de nuevo abono tras pago: 409 | POST | 409 | 1/1 |
| 04.14 · Consultar cobro pagado | GET | 200 | 2/2 |
| 04.15 · Listar cobros por persona | POST | 200 | 3/3 |
| 04.16 · Crear cobro empresarial pendiente | POST | 201 | 3/3 |
| 04.17 · Actualizar cobro empresarial | PUT | 200 | 3/3 |
| 04.17a · Cobro: versión obsoleta | PUT | 409 | 1/1 |
| 04.17b · Cobro: falta versión | PUT | 400 | 1/1 |
| 04.17c · Cobro: comprobar edición y saldo conservados | GET | 200 | 4/4 |
| 04.18 · Consultar cobro empresarial | GET | 200 | 3/3 |

### P03

| Solicitud | Método | HTTP | Tests |
|---|---|---:|---:|
| 18.04 · Admin A no modifica persona B | PUT | 404 | 1/1 |
| 18.05 · Admin A no consulta empresa cliente B | GET | 404 | 1/1 |
| 18.06 · Admin A no consulta cobro B | GET | 404 | 1/1 |
| 18.07 · Admin A no abona cobro B | POST | 404 | 1/1 |
