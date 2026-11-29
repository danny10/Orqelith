# E1-R9 — Current acceptance and technical status record

**Local cutoff: 2026-11-29 (America/Bogota).** [Español](VALIDACION-E1-R9.es.md) · [Postman](POSTMAN.md) · [Testing](TESTING.md)

## Status and scope

The user confirmed all 12 functional acceptance blocks, including P01 (15), P02 (21), P03 (4): 40/40 requests and their Test Results passed. R9 was accepted in Organizations and Users, not an extra block. The user confirmed preservation of person/charge data and versions after P03 and restoration of the original admission settings for Clientes and Cobros. Acceptance applies to observed scenarios, not every possible path. Do not repeat these checks for this delivery.

| Block | Result |
|---|---|
| Personal space | Passed: edit, notice and comparison, applied selection and observed automatic refresh |
| Checkboxes and radio buttons | Visually accepted in observed scenarios (two blocks) |
| Personal account state | Passed: already-completed operation without replay |
| Two-stage approval | Passed: duplicate decision blocked; distinct second approver |
| User data prefill | Passed: persisted data and cancellation without write |
| Mixed batch operations | Passed: counters and business-rule rejection |
| All-completed batches | Passed: notice and refresh without second write |
| Angular permission isolation | Passed: observed context-switch scenario |
| P01–P03 | Passed: three blocks, 40 requests |
| R9 (additional) | Click noninteractive area of selectable rows in Organizations and Users; not dialogs or tables without selection checkboxes |

## E3 technical evidence

User screenshots in `Desktop\Orqelith_Validacion`: .NET SDK 10.0.401, test runtime 10.0.12, Node 26.13.1, npm 11.20.0. Seven-project Release build passed (11.2 s). Non-SQL xUnit: Auth 179, Clientes 69, Cobros 81; 329/329 total. Prettier and ESLint passed; Angular development and production builds passed (6.697 and 6.828 s), initial production size 629.98 kB, estimated transfer 150.39 kB. Vitest 46 files and 222/222 tests. Total automated 551/551. NuGet including transitives and npm: zero reported vulnerabilities at execution. Nonblocking experimental localStorage warning.

**Local E3 technical closure (2026-11-29):** both formatting-only C# files matched E5 and `dotnet format whitespace --verify-no-changes` returned 0. Gitleaks on the clean E5 source (5.58 MB) returned 0 with no findings. That command did not scan Git history. The 551 tests refer to the earlier validation execution, not a new E5 test run.

## E6 local update (2026-11-29)

User screenshots and confirmation: 631/631 inventoried source backup files verified; original installation updated with 532 unchanged, 99 replaced and 53 added files, no deletions; all 684 E5 hashes verified. Three SQL COPY_ONLY backups with CHECKSUM passed RESTORE VERIFYONLY (not a test restore). Nine pending migrations were applied to existing databases: six Auth and three concurrency migrations. Initial concurrency attempts did not complete; the generated EF SQL for the three migrations was subsequently applied with prechecks and per-database transactions. Final history: Auth 18, Customers 7, Charges 9 (34/34). All four ROW_VERSION columns in Membresia, Empresa, Persona and Cobro returned length 8. The user confirmed original backend and frontend startup. No new database or administrator was created during this update.

**Pending:** hosted CI, Git history scanning, CodeQL, unused dependencies, isolated SQL integration tests (excluded by user instruction), clean installation on another PC, complete Postman collection execution, test restore and production deployment. E4 collection review was structural, not a rerun. This delivery has not yet been published to GitHub. Do not close ORQ-AUD-002 or claim production certification based on these results alone.

## Accepted Postman inventory

Status codes and assertion counts derive from the E1-R9 collection; acceptance derives from user confirmation, not assistant execution.

### P01

| Request | Method | HTTP | Tests |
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

| Request | Method | HTTP | Tests |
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

| Request | Method | HTTP | Tests |
|---|---|---:|---:|
| 18.04 · Admin A no modifica persona B | PUT | 404 | 1/1 |
| 18.05 · Admin A no consulta empresa cliente B | GET | 404 | 1/1 |
| 18.06 · Admin A no consulta cobro B | GET | 404 | 1/1 |
| 18.07 · Admin A no abona cobro B | POST | 404 | 1/1 |
