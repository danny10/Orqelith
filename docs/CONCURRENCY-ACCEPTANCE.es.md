> **Estado vigente E1-R9 / E6 (29/11/2026):** 12/12 bloques y 40/40 solicitudes P01–P03 aprobados; 551/551 pruebas automatizadas no SQL. Consulte [acta y pendientes](VALIDACION-E1-R9.es.md). Formato C# y Gitleaks del código limpio E5 aprobados; original actualizado, 34/34 migraciones y arranque local confirmado. Las cifras anteriores son históricas. CI remoto, historial Git, CodeQL, pruebas SQL aisladas, instalación limpia y producción pendientes.

# Concurrencia integral — E1-P3: aceptación

[English](CONCURRENCY-ACCEPTANCE.md) · [Comercial](CONCURRENCY-COMMERCIAL.es.md) · [Administrativa](CONCURRENCY-ADMINISTRATIVE.es.md)

## Alcance y criterios

E1-P1 V4 y E1-P2 V3 superaron los comandos de validación técnica del desarrollador. No se ha completado aceptación funcional. E1-P3 integra la presentación de conflictos del frontend administrativo, conserva el token de la consulta original y los borradores no secretos rechazados. No introduce migraciones, cambios de contratos HTTP del servidor, dependencias ni cambios financieros. El candidato debe superar las herramientas reales antes de sincronizar las copias de validación y Git local. No publicar ni migrar bases originales durante estas pruebas.

Un HTTP 409 puede representar una versión obsoleta u otro conflicto de negocio. Se presenta el detalle de ProblemDetails mediante el modal corporativo, sin afirmar que todo 409 sea concurrencia. No se reemplaza automáticamente un token, no se fusionan cambios y no se reintenta una escritura rechazada. Los borradores quedan bloqueados para guardar hasta cerrarlos y volver a abrir la versión consultada. Las confirmaciones sin formulario persistente conservan el motivo para revisarlo. Los borradores no se guardan en almacenamiento del navegador. La creación de cuentas sigue descartando contraseñas iniciales; no se conservan en un borrador de conflicto. Los errores de red no se equiparan a un rechazo 409: el mecanismo existente de reintento idempotente de solicitudes de flujo se conserva.

## Inventario de caminos de escritura revisados

| Recurso / operación | Control existente o incorporado en E1 | Prueba manual |
|---|---|---|
| Organización: ficha, estado individual y lote | RowVersion y transacción; estado reevaluado en servidor | F02, F04 |
| Membresía: edición directa, acceso, asignación y lote | RowVersion SQL E1-P2, autorización y transacción | F03 |
| Cuenta empresarial: datos y estado | ConcurrencyStamp de Identity; selección masiva E1-P2 | F03 |
| Cuenta personal: estado | ConcurrencyStamp de Identity; validaciones de cuenta | F07 |
| Espacio personal | GUID Version con ConcurrencyCheck | F07 |
| Unidades de estructura | GUID Version con ConcurrencyCheck | F05 |
| Asignaciones de sucursal | Versión de asignación (null representa inexistencia); validación de contexto | F05 |
| Admisión de módulos | GUID Version; validación de contexto y permisos | F05 |
| Reglas, solicitudes y decisiones de flujo | Versiones de regla, solicitud y origen; ID de solicitud para idempotencia; transacciones | F06 |
| Persona y Empresa | RowVersion de Persona y del detalle Empresa E1-P1; auditoría atómica | P01 |
| Cobro pendiente | UPDATE condicional por versión, estado y organización E1-P1 | P02 |
| Pago y abono | Saldo condicionado, transacción, clave de idempotencia y Outbox; no requieren token de un formulario de edición | P02 |
| Altas de recursos | Unicidad, restricciones y transacciones existentes; no se exige token de un registro inexistente | F02–F07, P01–P02 |
| MFA, contraseña, correo, sesiones, contexto | Operaciones de seguridad específicas de estado servidor y concurrencia de Identity; no se cambia su contrato | F01, F08 |
| Roles y perfil de usuario | Los endpoints de catálogo/perfil consultados son de lectura | F01 |

La matriz documenta los mecanismos encontrados en el código, no certifica ausencia de carreras en cada intercalado posible. La protección de servidor y la autorización son independientes de las guardas de Angular. No se sustituyen transacciones financieras ni validaciones de seguridad por un token cliente. Los hallazgos de endurecimiento de repositorio y firma JWT asimétrica quedan fuera de E1.

## Preparación de la única campaña funcional

1. Exigir que el procedimiento técnico E1-P3 termine correctamente. Conservar el ZIP final formateado y el manifiesto acumulado generado en el equipo. No usar una versión candidata sin pruebas.
2. Ejecutar únicamente `Orqelith_Validacion`. Las conexiones de los tres servicios deben apuntar a tres bases SQL **de aceptación aisladas**, nunca a las originales. Usar datos ficticios, copias privadas de configuración y credenciales de prueba. Comprobar explícitamente las variables de proceso `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING` y `COBROS_DB_CONNECTION_STRING`, sin mostrar contraseñas. Las fábricas EF pueden usar nombres originales si faltan las variables: no ejecutar `database update` sin verificar los destinos. No ejecutar `SETUP_WINDOWS.ps1 -AllowExisting` para estas pruebas. Si se usan bases nuevas, aplicar las 34 migraciones (Auth 18, Clientes 7, Cobros 9) solo allí y crear el Global mediante `scripts/CREAR_ADMIN_GLOBAL_LOCAL.ps1` con Auth detenido. El proceso debe conservar las conexiones aisladas cuando lance las APIs mediante `scripts/INICIAR_LOCAL.ps1`. Iniciar Angular desde `frontend` con `npm.cmd ci` y `npm.cmd start`.
3. Utilizar dos perfiles independientes de navegador, no dos pestañas que compartan credenciales de sesión. Usar dos administradores autorizados o dos sesiones independientes de la misma cuenta si la política lo permite. Para operaciones de flujo, usar los responsables y solicitantes de prueba adecuados. Nunca editar al último administrador, ni suspender una organización real. Abrir ambos formularios o confirmaciones **antes** de que el primer usuario guarde.
4. Registrar cada caso con resultado, captura sin secretos, versión del paquete, código HTTP y cambio observado. En DevTools Network observar la solicitud, no exportar JWT ni cookies. Los IDs y tokens de concurrencia no se muestran como columnas de UI. No utilizar F5 para resolver conflictos: cerrar el borrador y abrir de nuevo desde la lectura actualizada.

## Angular: pruebas F01–F08

| Caso | Pasos | Aceptación |
|---|---|---|
| F01 — Acceso | Login Global con MFA real; crear cuentas de prueba con activación administrativa; primer cambio obligatorio de contraseña; seleccionar organización; consultar perfil y sesiones. | MFA y permisos intactos; ninguna ID técnica en la tabla; la sesión no se pierde por actualizar una vista. |
| F02 — Organización | Crear organización A con dos administradores de prueba. Abrir su ficha en A y B; A modifica un campo y guarda; B intenta otro valor sobre la versión anterior. | Primer cambio persiste; B ve conflicto en modal, conserva formulario y Guardar queda bloqueado; cerrar/recargar obtiene el valor de A, sin F5. Después una edición nueva debe guardar. |
| F03 — Usuarios y membresías | Crear dos operadores ficticios. Editar el mismo acceso en ambos perfiles (roles/permisos); A guarda; B confirma. Repetir con un lote que contiene una membresía modificada por A. Repetir estado de cuenta global tras editar los datos de la misma cuenta. | Una sola actualización válida; lote rechazado sin cambios parciales; modal de revisión conserva selección, motivo o rol/permisos; cerrar actualiza listado. No se reactiva una cuenta bloqueada manualmente por alterar membresías; último administrador protegido; sesiones revocadas cuando corresponde. |
| F04 — Estado empresarial | Usar una organización B prescindible. Abrir confirmación de estado en A y B, cambiar ficha/estado en A y confirmar selección antigua en B. Restaurar estado desde una consulta nueva. | Rechazo de versión obsoleta, motivo revisable; no sobrescritura ni cambios parciales; selección actualizada; acceso de otras organizaciones preservado. |
| F05 — Estructura y módulos | Crear sucursal, departamento y centro de costos. Editar una unidad simultáneamente. Asignar un operador a sucursal y probar cambios simultáneos. Pausar/reanudar nuevas altas de un módulo desde dos confirmaciones. | Datos previos conservados, modal de conflicto o bloqueo previo de versión obsoleta; sin reenvío; operaciones válidas y lecturas existentes conservan permisos. |
| F06 — Flujos | Crear regla con responsables válidos; editarla simultáneamente. Crear solicitud y abrir la misma decisión autorizada en dos sesiones del responsable; confirmar la primera y luego la segunda. Verificar reemisión vinculada permitida y la ruta de solicitud tras fallo de red según las pruebas existentes. | Regla y decisión no se sobrescriben; borrador rechazado bloqueado; no se reemite automáticamente un 409; la recuperación idempotente tras fallo de red sigue funcionando; sin ejecución financiera. |
| F07 — Personal | Global crea una cuenta personal de prueba; abrir estado en A y B; guardar A y confirmar B. En la cuenta personal abrir el mismo espacio en dos sesiones, editar A y luego B. | Estado no se sobreescribe; motivo/nombre conservado para revisión; nueva consulta recibe versión de A; la cuenta personal no obtiene acceso empresarial. |
| F08 — Regresión de seguridad y visual | Como operador/consulta, probar menús y accesos autorizados; intentar acceder a otra organización; cambiar contexto o cerrar sesión con modal abierto. Probar paginación, filtros, modo de edición, refresh de fondo y auditoría. | Sin cruces de organización, permisos no ampliados, borrador/modal antiguo no expone datos al cambiar contexto, sin saltos de página, sin errores rojos fugaces al cerrar, encabezados Emerald y auditoría intactos. |

## Postman: solo cobertura comercial que no tiene interfaz Angular

Usar la colección y el entorno de ejemplo actualizados (207 solicitudes) de `postman/`. La guía detallada de variables es [TESTING-GUIDE.es.md](../postman/TESTING-GUIDE.es.md). No ejecutar Runner sobre toda la colección. Activar `confirmarValidacion=BD_AISLADA_VERIFICADA` únicamente después de comprobar los tres destinos. Introducir claves y TOTP localmente; nunca publicar el entorno con valores activos. No regenerar claves de idempotencia de un mismo intento.

- **Preparación:** 00.01–00.06; para un Global nuevo configurar MFA con 01.01–01.03 una sola vez; para MFA ya activo empezar en 01.04. Completar login y contexto mediante 02.01–02.03 con una organización de prueba nueva (o consultar una existente de aceptación, configurar sus variables y seleccionar su contexto). No duplicar altas ya realizadas en Angular. Verificar respuestas y variables capturadas antes de seguir.
- **P01 — Clientes:** ejecutar 03.01–03.08d en el orden de la colección. 03.05a y 03.08a/b: 409; 03.05b y 03.08c: 400; 03.05c y 03.08d: 200 y versión/datos de la primera edición conservados. No insertar datos reales.
- **P02 — Cobros/pagos:** ejecutar 04.01–04.18 en orden, incluidas 04.17a/b/c. Validar saldo 500000 → 300000 → 0, exactamente dos movimientos del cobro pagado, sobrepago 409, idempotencia sin duplicación, edición de cobro pendiente con token vigente, rechazo 409 de token anterior, 400 sin token y GET que conserva datos y saldo. Los casos negativos esperados son éxitos de la prueba, no fallos del sistema.
- **P03 — Aislamiento API:** con Admin Empresa A autenticado y en contexto A (usar login/MFA y selección de contexto de 05.09–05.10 con las variables de las cuentas de prueba), crear o consultar una persona de B usando el Global en B (12.02–12.03). Guardar `personaBId` y su versión actual desde la consulta. Ejecutar 18.04 con token A válido y token de concurrencia válido de B: 404; volver a consultar con Global B y comprobar que no cambió. Complementar 18.05–18.07 solamente si se han creado los recursos correspondientes en B. No ejecutar los sondeos de rate limit ni los flujos disruptivos de recuperación por duplicación.

Si una comprobación de Angular no puede provocar el conflicto porque la UI bloquea preventivamente la acción, documentar la guarda y usar la prueba SQL existente; usar Postman para ese endpoint solo si la aceptación del contrato queda sin evidencia suficiente. Los resultados automatizados anteriores no sustituyen los casos F01–F08 y P01–P03.

## Cierre

No dar por cerrado ORQ-AUD-002 con el paquete candidato. Deben constar: compilación, formato/lint, xUnit, SQL aislado, Vitest, modelos EF, auditorías de dependencias y escaneo de secretos; aceptación funcional registrada; respaldo y aprobación explícita; publicación única con CI y merge; sincronización del original y sus bases solo con los destinos comprobados y plan de reversión. No eliminar datos ni efectuar rollback de migraciones sin respaldo y código compatible. E2 y E3 siguen pendientes.

## Recuperación de edición: paquete R1

Aplicable a Información empresarial (organización) y edición de un espacio personal ya creado. Los demás formularios conservan su bloqueo y mecanismo de recuperación anterior hasta su integración específica. Los modales de conflicto compartidos reciben el ajuste de tamaño y espaciado. No se cambia el backend ni el esquema.

1. En dos sesiones, abrir el mismo registro antes de guardar. En A modificar el nombre; en B modificar el nombre y otro campo independiente (por ejemplo, teléfono en Información empresarial). Guardar A y luego B. B debe recibir el conflicto, mantener el borrador y bloquear Guardar.
2. Cerrar el aviso; abrir Revisar diferencias desde el aviso superior. Cerrar el comparador sin elegir: el borrador y el bloqueo deben permanecer. Abrirlo nuevamente y elegir el valor actual para el nombre. Continuar editando: debe mantenerse el teléfono de B y el nombre de A, sin enviar una escritura. Guardar explícitamente y comprobar ambos valores.
3. Repetir el conflicto eligiendo la modificación propia; comprobar que se exige guardar por separado. Probar cambios independientes: el comparador no debe exigir decisiones si los campos no colisionan. País/departamento/ciudad y tipo/número de identificación se revisan como grupos atómicos.
4. Provocar un nuevo cambio en A mientras B revisa las diferencias. Guardar B: debe detectarse un nuevo conflicto con el servidor, no reintentar automáticamente. Confirmar que una respuesta de otro contexto no modifica el borrador.
5. Repetir con el nombre del espacio personal existente. La creación concurrente de un espacio no se transforma automáticamente en edición. Restaurar los datos de prueba al finalizar.
6. Comprobar navegación, modo oscuro, teclado, textos largos y ventana estrecha. Revisar que los modales de éxito y los permisos existentes no hayan cambiado.

El paquete R1 no constituye aceptación integral; quedan pendientes membresías, operaciones masivas, estructura, sucursales, módulos, flujos, cuentas y demás operaciones sensibles. No se requiere Postman adicional para este paquete de UI; se conserva el plan comercial previo.

## Recuperación de edición: paquete R2

Estructura empresarial: editar una unidad existente simultáneamente; A cambia el nombre y B cambia el nombre y/o estado con un motivo. Tras el 409, revisar diferencias. Conservar el motivo, decidir el nombre si colisiona y reconfirmar explícitamente el cambio de estado si procede. Continuar editando no escribe. Guardar con la versión consultada y repetir si hay un nuevo conflicto. Si la unidad ya no está en la página consultada, mantener el borrador bloqueado; no adoptar otra unidad. Las altas con conflicto no se convierten en ediciones.

Asignaciones de sucursales y cuentas personales: abrir la misma acción sobre el mismo registro en dos sesiones. A confirma primero. B conserva el motivo y revisa el estado: si ya se realizó la acción solicitada, B no puede invertirla ni enviarla otra vez. Si la acción sigue siendo posible y el estado no cambió, elegir explícitamente la modificación propia; confirmar por separado con la nueva versión. Elegir el estado actual mantiene la operación bloqueada hasta cancelar o revisar de nuevo. Un registro ausente o no elegible no se reautoriza. Las contraseñas de aprovisionamiento no se conservan en la recuperación.

Repetir cancelación del comparador, cambio de contexto durante la lectura y un nuevo conflicto al guardar. No utilizar usuarios críticos para las pruebas de estado. R2 no cierra la aceptación: permanecen pendientes la integración de membresías, permisos, lotes, estados empresariales, módulos y flujos, y la campaña funcional integral. No se cambian migraciones, endpoints, dependencias ni Postman.

## Recuperación transversal: R3

Usuarios y membresías: editar una cuenta desde dos sesiones, cambiar campos independientes y verificar que ambos se conservan; comprobar que país/tipo/número de documento y residencia se revisan como grupos. La edición de acceso exige seleccionar explícitamente el grupo completo de rol, permisos y estado; no unir permisos automáticamente. Cerrar el comparador conserva el borrador. La operación debe confirmar por separado la versión revisada. Si una cuenta o membresía desaparece de la página o deja de estar autorizada, el borrador sigue bloqueado.

Lotes de membresías, asignaciones y cuentas: comprobar que el motivo y la selección se conservan, no se reduce ni amplía automáticamente el conjunto, se consulta el estado actual, se reconfirman todos los registros y el diálogo final permite confirmar explícitamente. Si un registro ya no es elegible, la selección no puede recuperarse íntegramente o el destino ya está asignado, no ejecutar un lote parcial. Descartar permite preparar otra operación deliberadamente. Probar selección simple y agrupada, permisos, filtros, cancelación y nuevo 409.

Estados empresariales: probar activación y desactivación sobre organizaciones de prueba no críticas. Revisar los estados antes de reconfirmar; el impacto se consulta nuevamente y el motivo se conserva. Si una organización ya alcanzó el estado solicitado, mantener bloqueado el lote completo; nunca invertir la operación.

Módulos: pausar/reanudar altas con dos sesiones. Conservar el motivo tras un conflicto y requerir confirmación separada con la versión consultada. Si el cambio ya se aplicó, no invertirlo ni repetirlo. Verificar que el cambio no altera permisos ni las operaciones sobre registros existentes.

Flujos: editar reglas concurrentemente, conservar texto independiente y revisar responsables y estado conjuntamente sin mostrar identificadores internos. Una decisión no puede pasar a otra etapa, responsable o solicitud. Mantener bloqueada cualquier solicitud cuyo envío resulte ambiguo o cuyo identificador colisione; no cambiar su carga idempotente. Solo el rechazo explícito por regla obsoleta permite revisar una regla actual autorizada y volver a confirmar, sin generar otro identificador. Probar una y dos etapas, permisos, reemisión y cancelación. Una alta de regla no se convierte en edición de una regla existente.

Común: repetir un segundo conflicto después de revisar, cancelar el comparador, perder permisos y cambiar de contexto durante la consulta. No persistir borradores ni secretos en almacenamiento del navegador. Mantener la guía previa y realizar la aceptación funcional integral; Postman únicamente para cobertura comercial sin interfaz y verificaciones HTTP que sean necesarias. R3 no modifica el backend, las migraciones ni las dependencias.


## Actualización de la vista de información empresarial (R4)

Después de resolver un conflicto y guardar en B, volver a A en modo consulta. Comprobar que la información se actualiza sin F5 ni indicador de carga; el mecanismo compartido consulta cada 60 segundos en primer plano y al recuperar foco, con agrupación de eventos de 10 segundos. Abrir A en edición antes de guardar B y comprobar que el borrador y su versión original se mantienen; una nueva escritura obsoleta debe producir 409. No se realiza una escritura durante la actualización. No se cambia el backend ni las migraciones.


## E1-R5 — Recuperación de membresías y presentación compartida (candidato)

- Con las sesiones A y B en el proyecto de validación existente, abre un lote con la misma membresía de un operador y otra membresía elegible. A cambia únicamente la primera; B confirma su lote obsoleto. Comprueba que no se aplicó parcialmente.
- B elige Revisar diferencias. Cada registro original debe aparecer con su estado actual; el ya desactivado se reconoce sin repetir la escritura. Confirma la revisión y comprueba que se reabre directamente el modal de la operación, con el motivo conservado y sin guardar automáticamente.
- La nueva selección explícita no permite añadir membresías ajenas al conjunto revisado. Confirma solo los pendientes, o cancela para no escribir. Si todos tienen el estado solicitado, no se puede confirmar una escritura. Si falta un registro o su autorización/versión, se mantiene bloqueado y se informa mediante el modal. No se amplía el alcance para recuperar resultados ausentes de una página filtrada.
- En Editar acceso, después de resolver diferencias, debe abrirse directamente el editor con los valores elegidos. El comparador identifica el módulo de cada permiso. No combina privilegios automáticamente.
- En Editar cuenta se consulta una proyección reciente del mismo usuario y organización; se conservan los campos realmente almacenados. Los perfiles históricos incompletos no se rellenan por inferencia; se informa al usuario sin marcar todos los campos como erróneos al abrir. Si no se recupera una identidad editable inequívoca, no se abre el editor.
- Verifica el estilo compartido de casillas nativas en tablas, modales y formularios (normal, seleccionada, parcial, deshabilitada, foco de teclado y contraste forzado). No se sustituyen eventos ni semántica de selección.

Pendiente: revisión de precarga y recuperación directa en los demás módulos. Esta entrega no supone aprobación funcional ni modifica backend, migraciones, original o repositorio remoto.

## E1-R6 — Ciclo de recuperación y presentación transversal (candidato)

Estas reglas sustituyen las instrucciones anteriores sobre paneles residuales, operaciones ya realizadas y confirmaciones de recuperación. No se cambian contratos HTTP, migraciones, dependencias ni reglas de autorización del servidor.

- Edición: cargar los valores persistidos del registro exacto. Información empresarial y espacio personal utilizan su proyección actual; cuentas utilizan la consulta de proyección exacta de R5; unidades y reglas toman los campos de la fila vigente. Si una cuenta histórica carece de datos personales, no inferirlos del nombre visible. El motivo de auditoría es nuevo para cada operación, salvo recuperación explícita del mismo intento.
- Abrir editores de unidad, espacio, regla y acciones sensibles en dos sesiones. El editor de B debe cerrarse temporalmente antes de abrir la revisión; no se destruye el borrador por la suspensión. Resolver únicamente conflictos reales, recuperar directamente el editor y comprobar que no se escribe hasta una confirmación expresa. Si no existen diferencias incompatibles, adoptar los campos compatibles sin un comparador redundante.
- Estado ya alcanzado: en organizaciones, membresías, módulos, asignaciones y cuentas personales, consultar primero el estado actual tras 409. Si todas las acciones ya se realizaron, mostrar un único modal informativo, sin selector ni formulario vacío, y actualizar al cerrarlo. No invertir ni repetir el cambio. Una decisión de aprobación que cambió de etapa, estado o responsable no se traslada a otra etapa ni se reenvía.
- Lote mixto: A procesa uno de los registros originalmente seleccionados; B recibe 409. Los completados no requieren una elección redundante. Revisar los pendientes y reabrir la confirmación con el motivo y el alcance revisado. La nueva escritura requiere confirmación explícita, excluye los ya completados y nunca incorpora recursos que no formaban parte de la selección inicial. Si falta un recurso o autorización, no ejecutar parcialmente el lote rechazado. Si falla temporalmente la lectura, ofrecer nueva revisión o descarte en modal, sin reintentar escrituras.
- Cancelar o cerrar: verificar actualización de tabla, indicadores y selección sin F5. No dejar paneles ni botones de recuperación sobre los listados de usuarios, organizaciones y módulos. En editores de datos se conserva el acceso a la revisión mientras exista un borrador bloqueado que todavía pueda revisarse.
- Casillas nativas Emerald de 16 px: comprobar selección múltiple independiente, foco, contraste forzado, estados parcial y deshabilitado. Una operación nueva de membresías empieza sin marcar. La recuperación mantiene exclusivamente la selección explícita anterior. Asignar empresa mantiene radio por usuario porque debe elegir un solo origen. Operaciones de cuenta usan la selección explícita de cuentas del listado.
- Validar especialmente pérdida de autorización, cambio de contexto, segundo 409, cancelación, lote con pendientes y lote sin pendientes, y una decisión de flujo cuya etapa cambió. Las pruebas comerciales P01–P03 y la aceptación funcional restante siguen pendientes. No repetir la preparación de ambientes; utilizar las bases locales de validación existentes.

## E1-R7 — Espacio personal y controles Emerald (candidato)

- Única excepción específica para alta concurrente: cuando el POST del propio espacio devuelve 409, suspender el editor y consultar el espacio de la cuenta autenticada. Si los nombres difieren, presentar el comparador con selección explícita. Elegir el nombre vigente o coincidente termina sin escribir. Elegir la propuesta convierte el borrador en edición del mismo espacio, con su versión vigente, y exige Guardar por separado. No reintentar el POST ni sobrescribir automáticamente. Si la lectura no devuelve el espacio del propietario esperado con versión, mantener el borrador bloqueado. Las demás altas, operaciones de estado y financieras conservan sus reglas previas.
- Casillas y radios nativos: indicador visual de 14 px, área interactiva de 24 px, selección por teclado, estados marcados/parciales/deshabilitados y foco visible. El comparador conserva el diálogo Angular Material y usa los mismos radios nativos que el resto de formularios. Los estados y semántica de selección múltiple no cambian. En contraste forzado se usa la presentación nativa del sistema.
- Alcance restante acordado: Estado de cuentas personales; flujo de aprobación de dos etapas; precarga persistida al editar usuarios; lote mixto; lote sin pendientes; aislamiento al cambiar de organización; Postman P01–P03. Espacio personal y apariencia se revalidan únicamente tras aplicar esta corrección. No crear otra base de datos ni administrador, ni repetir la campaña aprobada. No cambiar JWT, inactividad o duración de sesión.
- Este candidato no representa aprobación técnica ni funcional. Conservar la línea base R6 y el manifiesto incremental; validar antes de sincronizar el original o publicar.

## E1-R7 V2 — Resolución definitiva de Espacio personal (candidato)

- Sustituye exclusivamente el flujo R7 anterior de alta y edición concurrente del nombre del espacio personal. Primero se muestra «Conflicto de operación»; «Revisar diferencias» cierra el aviso y consulta la versión vigente del espacio del propietario autenticado. Si los nombres son distintos, el comparador no preselecciona ninguna opción y muestra «Aplicar selección», sin «Continuar editando».
- Confirmar el nombre vigente conserva el registro sin escritura; confirmar la propuesta ejecuta una única actualización versionada, sin reabrir el editor ni repetir el POST. Si los nombres son iguales, tras revisar se consulta el estado sin escritura. Cerrar el comparador conserva el borrador bloqueado. Un nuevo 409 exige una nueva decisión explícita. El resultado de otra cuenta o sesión se descarta; la autorización del servidor no cambia.
- El comparador compartido mantiene su comportamiento previo por defecto. La selección explícita con aplicación directa se habilita solo en Espacio personal. No se modifican otros flujos, estilos Emerald de R7, dependencias, migraciones ni sesiones. No se amplía el alcance de aceptación funcional. Validar en el ambiente existente y no publicar hasta su aprobación.

## E1-R8 — Recuperación de estados empresariales (candidato)

- La consulta de impacto puede rechazar con 409 por reglas de negocio, no solo por una versión obsoleta. Una organización inactiva necesita un administrador empresarial habilitado o suspendido por organización. Sin él, mostrar el detalle del servidor en un único modal; no abrir un comparador ni habilitar la empresa automáticamente. No crear cuentas para eludir esta protección.
- La selección de organizaciones puede contener estados mixtos. Reactivar solo incluye las inactivas seleccionadas; Desactivar solo incluye las activas seleccionadas. El contador indica los objetivos de cada acción; el impacto y el motivo se confirman antes de escribir.
- Tras un 409, consultar los IDs explícitos originales mediante el filtro opcional `ids` de `POST /api/organizaciones/listar` (1–100 GUID distintos, no vacíos). Se conserva la autorización existente de Administrador Global con MFA. No hay una consulta por registro ni dependencia de la página o filtro visual. No se cambia el contrato de los consumidores existentes ni el esquema SQL.
- Si todos los objetivos ya alcanzaron el estado solicitado, mostrar Operación ya realizada, sin segunda escritura. Si quedan pendientes y cambió la versión o el conjunto de objetivos, volver a calcular el impacto y abrir la confirmación únicamente para ellos, conservando el motivo. No se añade un objetivo ni se invierte la intención. No reintentar una escritura automáticamente. Si falta un registro, autorización o versión, detener todo el lote. Si falla temporalmente la lectura, permitir volver a consultar o descartar, sin volver a escribir. Si la consulta devuelve las mismas versiones y estados, informar el rechazo original; no mostrar radios. Cancelar o aceptar un mensaje terminal limpia la selección y actualiza la lista.
- Alcance funcional: Espacio personal, checkboxes/radios, cuentas personales, aprobaciones de dos etapas y precarga de usuarios ya observados/aprobados en la campaña R7 V2; conservarlos. Solo revalidar los dos bloques de operaciones masivas corregidos, completar aislamiento de permisos y Postman P01–P03 acordados. Empresa Demo Orqelith B aparecía inactiva con cero usuarios; no asumir que puede reactivarse. Verificar el rechazo de elegibilidad y usar una organización de prueba existente con administrador viable para comprobar el caso de operación ya realizada, sin alterar cuentas críticas.
- No se requieren migraciones, nuevas bases ni administradores. La aceptación final sigue pendiente de ejecución de las pruebas en el PC. No publicar ni modificar el original.

## E1-R9 — Selección por fila

Mejora solicitada durante la aceptación de R8. Las tablas de Organizaciones y Usuarios
permiten alternar el checkbox desde una celda no interactiva de la fila. Se usa la misma
selección, se mantienen las restricciones y la selección múltiple. Botones, enlaces y
controles conservan su comportamiento; no se aplica en modales, formularios ni tablas
sin selección. La directiva compartida permite reutilizar este comportamiento en tablas
futuras. No cambia el contrato de las APIs ni se amplía la campaña de aceptación.
