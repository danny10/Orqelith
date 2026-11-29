> **Estado vigente (25/11/2026):** [Aceptación técnica y checklist de producción](ACCEPTANCE-2026-11-25.es.md). 225/225 pruebas automatizadas, cero fallidas u omitidas; auditorías NuGet/npm previas sin vulnerabilidades detectadas (antes del ajuste refresh). Este corte sustituye cifras y pendientes históricos contradictorios.

# Tramavirel — Modelo de seguridad multiempresa (candidato para integración)

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

## Roles y responsabilidades

- **AdministradorGlobal**: gestiona organizaciones y sus administradores; puede operar con datos de las organizaciones, pero para consultar, crear o modificar datos de negocio selecciona explícitamente una organización en el token. Necesita TOTP para acciones sensibles. El rol anterior `Administrador` se mantiene únicamente como legado **sin privilegios**; no se promociona automáticamente.
- **AdministradorEmpresa**: actúa exclusivamente en organizaciones donde existe una membresía activa como administrador; gestiona datos de su empresa y los permisos de sus operadores. No crea organizaciones ni administradores empresariales. Necesita TOTP para operaciones privilegiadas.
- **Operador**: solo los permisos asignados expresamente. Puede leer clientes, consultar/crear cobros, consultar/registrar pagos según `Permissions.OperatorAllowlist`. No puede crear/editar personas o empresas cliente, crear organizaciones, asignar roles ni ver auditoría.
- **Consulta**: rol legado sin capacidad de negocio en el modelo nuevo; pendiente de redefinición si fuera necesario.

La empresa **cliente** de `OrqelithClientes` es una persona jurídica; la **organización** es una cuenta que utiliza la plataforma y se administra en Auth. Son entidades diferentes.

## Mecanismos

1. Registro público rechazado (403); el alta no global exige membresía.
2. Confirmación de correo (SMTP opcional, requerido para incorporar usuarios a organizaciones). En Development existe CLI offline `--dev-confirm-email` **solo después de verificar titularidad**.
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
| Persona / empresa cliente: leer | Solo org seleccionada | Solo propia org | Solo si `clientes.read` |
| Persona / empresa cliente: crear/editar | Solo org seleccionada | Solo propia org | No |
| Cobros: leer/crear/editar | Solo org seleccionada | Solo propia org | Según permiso y propiedad del cobro |
| Pagos y abonos | Solo org seleccionada | Solo propia org | Según permiso y propiedad del cobro |
| Auditoría empresarial | Sí | Solo la propia | No |

Las reglas financieras (idempotencia, saldos, transacciones, no sobrepago) siguen obligatorias para todos los roles.

## Límite de auditoría actual

`AuditoriaOperaciones` cubre escrituras por entidades guardadas con `SaveChangesAsync`, incluidos pagos. Los `ExecuteUpdateAsync` directos no generan por sí mismos un evento de auditoría de edición; requieren integración transaccional adicional si se busca trazabilidad normativa completa. No registrar contraseñas, JWT, códigos MFA ni claves SMTP.

## Operación y pendientes para producción

La separación lógica por organización y las políticas de acceso no sustituyen una auditoría de seguridad externa, penetración, pruebas dinámicas ni comprobación de distribución. Para producción deben evaluarse JWKS/clave asimétrica, TLS interno o mTLS, proxy de confianza configurado explícitamente, MFA de recuperación, monitorización, alertas, retención y protección de logs, backups probados, rotación centralizada de secretos y estrategia de recuperación entre servicios. Sin un servidor desplegado no se puede afirmar que existan esas capacidades operativas.
