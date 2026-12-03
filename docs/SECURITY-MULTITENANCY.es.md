# TRAMAVIREL — Modelo de seguridad multiempresa

[English version](SECURITY-MULTITENANCY.md).

Consulta [administración de organizaciones](API.es.md) y [seguridad y autorización](SECURITY-HARDENING.es.md) para los contratos y controles aplicables.

## Roles y responsabilidades

- **AdministradorGlobal**: gestiona organizaciones y sus administradores; puede operar con datos de las organizaciones, pero para consultar, crear o modificar datos de negocio selecciona explícitamente una organización en el token. Debe configurar MFA antes de acceder a la administración. El rol anterior `Administrador` se mantiene únicamente como legado **sin privilegios**; no se promociona automáticamente.
- **AdministradorEmpresa**: actúa exclusivamente en organizaciones donde existe una membresía activa como administrador; gestiona datos de su empresa y los permisos de sus operadores. No crea organizaciones ni administradores empresariales. MFA es opcional para este rol; se exige al iniciar sesión cuando está habilitado.
- **Operador**: solo los permisos asignados expresamente. No puede leer clientes; puede consultar/crear cobros, consultar/registrar pagos según `Permissions.OperatorAllowlist`. No puede crear/editar personas o empresas cliente, crear organizaciones, asignar roles ni ver auditoría.
- **Consulta**: acceso de solo lectura según `Permissions.ConsultaAllowlist` (`cobros.read`, `pagos.read`), sujeto al contexto y restricciones de recurso; no escrituras ni administración.

La empresa **cliente** de `OrqelithClientes` es una persona jurídica; la **organización** es una cuenta que utiliza la plataforma y se administra en Auth. Son entidades diferentes.

## Mecanismos

1. Registro público rechazado (403); el alta no global exige membresía.
2. La activación administrativa permite el alta sin SMTP y exige cambio de contraseña inicial. La confirmación por correo requiere configurar y verificar el proveedor; en Development, el CLI offline `--dev-confirm-email` solo se utiliza tras verificar titularidad.
3. Primer AdministradorGlobal mediante CLI offline `--bootstrap-global`, una sola vez. Debe enrolar TOTP antes de administrar.
4. Global crea organización y designa AdministradorEmpresa; este asigna operadores y permisos limitados, sin autoconcederse privilegios globales.
5. Login emite JWT firmado con `sid`, `org_id` si hay organización seleccionada, rol efectivo y permisos. Si existen varias membresías, usar `POST /api/auth/contexto/{organizacionId}` con cuerpo `{}`. MFA se verifica al iniciar sesión.
6. Cada petición protegida vuelve a validar sesión y membresías actuales contra Auth (revocación inmediata; **fail closed** si Auth falla). No se aceptan IDs de organización desde el DTO o headers para decidir autorización.
7. `ClientesDbContext` y `CobrosDbContext` aplican filtro por organización en SQL. Las escrituras reciben la organización del token, no del cliente. Cobros/Clientes se comunican reenviando el JWT; el cliente se verifica bajo la misma organización.
8. Los registros antiguos sin `ORGANIZACION_ID` quedan **invisibles** hasta que el propietario revise y concilie cada registro explícitamente. No existe asignación automática ni borrado.
9. Los cambios de membresía quedan auditados en `AuditoriaAuth` y revocan las sesiones afectadas. El registro de creación/modificación de entidades queda en `AuditoriaOperaciones` dentro de la misma llamada `SaveChanges` de EF.

## Política de autorizaciones

| Operación | Global | Admin empresa | Operador |
|---|---|---|---|
| Organizaciones: crear/listar | Sí | No | No |
| Membresía empresa: administrar | Sí | Solo operadores de su organización | No |
| Persona / empresa cliente: leer | Solo org seleccionada | Solo propia org | No autorizado |
| Persona / empresa cliente: crear/editar | Solo org seleccionada | Solo propia org | No |
| Cobros: leer/crear/editar | Solo org seleccionada | Solo propia org | Según permiso y propiedad del cobro |
| Pagos y abonos | Solo org seleccionada | Solo propia org | Según permiso y propiedad del cobro |
| Auditoría administrativa de organizaciones | Sí | No | No |

Consulta tiene únicamente permisos de lectura según la lista anterior. Las reglas financieras (idempotencia, saldos, transacciones, no sobrepago) siguen obligatorias para todos los roles que pueden escribir.

## Límite de auditoría actual

`AuditoriaOperaciones` cubre escrituras por entidades guardadas con `SaveChangesAsync`, incluidos pagos. Los `ExecuteUpdateAsync` directos no generan por sí mismos auditoría de EF. La edición de cobros registra explícitamente la auditoría en la misma transacción. Las demás escrituras masivas requieren comprobar su cobertura; no se afirma trazabilidad normativa completa. No registrar contraseñas, JWT, códigos MFA ni claves SMTP.

## Operación y pendientes para producción

La separación lógica por organización y las políticas de acceso no sustituyen una auditoría de seguridad externa, penetración, pruebas dinámicas ni comprobación de distribución. Para producción deben evaluarse JWKS/clave asimétrica, TLS interno o mTLS, proxy de confianza configurado explícitamente, custodia y recuperación de claves MFA, monitorización, alertas, retención y protección de logs, backups probados, rotación centralizada de secretos y estrategia de recuperación entre servicios. Sin un servidor desplegado no se puede afirmar que existan esas capacidades operativas.

## Datos históricos y verificación

El modelo utiliza `PROPIETARIO_USUARIO_ID` y `ORGANIZACION_ID` para las restricciones aplicables. Los registros legados sin organización quedan fuera de los filtros de negocio hasta una conciliación explícita y verificada. No asignar datos automáticamente al primer usuario ni al Administrador Global. Una sesión sin identificador válido no se puede renovar; corresponde iniciar sesión nuevamente.

Antes de una actualización de bases existentes, identifica la instancia y las bases de TRAMAVIREL, realiza respaldos comprobables y revisa la relación lógica `Cobro.PersonaId` entre servicios. Toda conciliación exige comprobar organización, propietario y relaciones de los registros, incluidos cobros y pagos, y contar con autorización expresa. No ejecutar escrituras masivas ni instrucciones de etapas anteriores. Para instalaciones nuevas sigue [SETUP](SETUP.es.md); para instalaciones existentes, [respaldo y recuperación](BACKUP-RECOVERY.es.md).

## Verificación

Utiliza organizaciones y datos ficticios en bases aisladas. Comprueba acceso permitido, acceso cruzado rechazado, sesión revocada, contexto ausente y conservación de datos tras un intento no autorizado. Consulta [Postman](../postman/TESTING-GUIDE.es.md) y [pruebas](TESTING.es.md).
