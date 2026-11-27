# Administración de organizaciones — entrega de integración

## Diseño y acceso

OrqelithAuth es propietario de Organizacion, Membresia, Usuario, RefreshToken y AuditoriaAuth. Las organizaciones no son las empresas cliente de OrqelithClientes. El global administra el listado completo (incluye inactivas); el contexto operativo se exige incluso al global en Clientes y Cobros. AdministradorEmpresa opera su ficha y sus usuarios no privilegiados; Operador y Consulta reciben una proyección limitada de su organización. El rol legado Administrador no otorga privilegios nuevos. La selección múltiple solo muestra membresías vigentes.

La interfaz conserva Emerald, avatar, Mi perfil, Mis sesiones, temas y MFA. Organizaciones en menú lateral para Global y roles sin contexto; los usuarios empresariales con contexto pueden consultar su empresa y cambiar de organización. Ingresar y salir de contexto rotan credenciales sin reiniciar la sesión. Los módulos comerciales futuros no se presentan como implementados.

## Contratos

Base `/api/organizaciones`; JSON camelCase. Listados POST con `pagina`, `tamanoPagina` (1–100), `ordenCampo`, `ordenDireccion` (`asc`/`desc`).

| Método / ruta | Contrato / autorización |
|---|---|
| POST /listar | Global MFA; busqueda, activa, pais, ciudad, moneda, tipoIdentificacion; resumen total/activas/inactivas |
| POST / | Global MFA; `{datos, administradores[], activa}`; 201; 1–50 administradores nuevos `{email,nombreCompleto,password,vincularExistente:false,enviarInvitacion}` |
| GET /{id} | Global o miembro en contexto propio; `{datos,puedeEditar,organizacionesDisponibles}`; datos fiscales y RowVersion solo administradores autorizados |
| GET /actual | Organización en el JWT |
| PUT /{id} | `{datos,rowVersion}`; admin autorizado; 409 si versión obsoleta |
| PATCH /{id}/estado | Global; `{activa,motivo,rowVersion}`; 200 con sesionesRevocadas |
| POST /{id}/usuarios/listar | Admin autorizado; busqueda, rol, activa |
| POST /{id}/usuarios | `{usuario,rol,permisos}`; 201 |
| PUT /{id}/usuarios/{usuarioId} | `{rol,permisos,activa}`; 204; no autoedición ni pérdida de último administrador |
| POST /{id}/usuarios/{usuarioId}/invitacion | Reenvío de cuenta activa sin correo confirmado |
| PUT /{id}/miembros | Compatibilidad de asignación Global, rechaza duplicados |
| POST /{id}/auditoria | Filtros actorId, accion, entidad, desdeUtc, hastaUtc; solo Global |
| POST /mias | Membresías activas del usuario |

`POST /api/auth/contexto/{id}` y `/api/auth/contexto/salir` (solo Global para salir) devuelven tokens nuevos; cuerpo `{}`. Registro público `/api/auth/register` devuelve 403. El bootstrap offline inicial sigue reservado para Global. Los usuarios previos sin membresía no pueden iniciar sesión; no se borran. El login de una cuenta con correo por confirmar solo permite acciones de cuenta sin contexto. Una sola membresía activa y correo confirmado habilitan contexto automáticamente; varias requieren selección.

Datos empresariales: nombre, razón social, nombre comercial, tipo/número identificación, correo, teléfono, sitio web HTTPS, país, departamento, ciudad, dirección, código postal, representante, URL HTTPS del logotipo, moneda, zona horaria, idioma. Campos nuevos opcionales para compatibilidad. La configuración fiscal avanzada y almacenamiento de archivos pertenecen a fases futuras. El administrador de empresa puede editar los campos corporativos, no cambiar el estado. Las cuentas existentes solo se vinculan con confirmación explícita y las condiciones vigentes del servicio; correo confirmado o acceso administrativo habilitado, no Global. Envío de correo tras commit: si falla, se conserva la cuenta y se ofrece reenvío; no se informa un éxito de envío falso. Correo deshabilitado por defecto. Usar activación administrativa (`enviarInvitacion=false`) y cambio obligatorio de contraseña inicial; no se necesita confirmar correo para esta modalidad. No se guarda secreto en auditoría.

## Seguridad y auditoría

MFA al login (si habilitada), cinco fallos de contraseña/código incorrecto, bloqueo 15 min; MFA solicitado sin código no consume intento. Access token 15 min, inactividad 30 min por actividad real, máximo absoluto 8 h. `ctx` distingue cada contexto y se conserva en refresh; cambiar o salir genera otro. Los tokens de versiones anteriores sin `ctx` requieren nuevo login tras migración. Validación remota de sesiones permanece obligatoria; SignalR revalida cada destinatario antes de emitir y monitorea conexiones. Una petición ya autorizada y en ejecución no equivale a una nueva petición después de la suspensión; probar condiciones de carrera reales antes de publicar.

Desactivar organización no cambia Usuario.Activo ni Membresia.Activa. Revoca sesiones de ese contexto y sesiones sin contexto de afectados sin otra empresa activa. Reactivar no revive tokens. Global mantiene la posibilidad de login global. Modificar membresías revoca sesiones del usuario (incluidas otras organizaciones por precaución); Global no puede otorgarse rol mediante estos endpoints. El último administrador de una organización activa se protege en los cambios de membresía. No hay endpoint de baja de administrador global; el bootstrap es operación offline controlada.

AuditoriaAuth se amplía con entidad, entidadId, valores anteriores/nuevos, campos modificados, motivo y transactionId. Escrituras de administración y sus eventos se guardan en transacción. RowVersion de organización se envía en Base64; conflicto 409. La auditoría no es un mecanismo inmutable frente a operadores de BD ni una certificación normativa. Para producción, permisos de BD, retención, monitorización y almacenamiento seguro de secretos son necesarios. No imprimir JWT ni secretos TOTP en logs. La IP no se registra en la ampliación: requeriría política de privacidad y proxy confiable.

## Validación y publicación

Importa colección Postman y entorno local. Introduce valores propios en entorno privado. Ejecuta manualmente el flujo por dependencias; las carpetas 11 y 12 son casos manuales, no una ejecución masiva. La ruta vigente es activación administrativa sin invitación; después cambiar contraseña inicial. MFA es obligatorio para Global y opcional para roles empresariales. Tras cada cambio de contexto conserva exclusivamente el JWT vigente; un JWT anterior solo se retiene temporalmente para prueba negativa. Antes de aplicar migración crea copia de la BD. El rollback de columnas elimina información nueva; preferir restaurar respaldo si ya hubo escrituras.

Prueba los tres roles; CRUD corporativo, duplicados, filtro/paginación, alta atómica ante fallo, vinculación explícita, invitación/reenvío, suspensión con otra empresa activa, última membresía administrativa, acceso cruzado, JWT antiguo tras reentrada, revocación, auditoría, 409, Ctrl+R, MFA, refresh e inactividad. Ejecutar xUnit, pruebas SQL aisladas y lint/build/Vitest Angular. Las pruebas nuevas y Postman no se han ejecutado contra SQL Server en el entorno de generación. No publicar sin superar estas puertas. El parche GitHub se verifica contra archivos conocidos y debe revisarse con git diff; no es una comparación con el remoto actual.

**2026-11-24:** [Contrato vigente de gestión empresarial y aceptación](REVISION_GESTION_EMPRESARIAL_2026-11-24.es.md). Este documento prevalece sobre los detalles históricos en caso de conflicto.


## Referencias vigentes

[Setup](SETUP.es.md) · [Project structure](PROJECT-STRUCTURE.es.md) · [Postman](POSTMAN.es.md) · [HTTP route inventory](API-ROUTES.es.md) · [Backup and recovery](BACKUP-RECOVERY.es.md).

Correo real pendiente; no exigir SMTP. Prevalece la guía de instalación y activación administrativa. PR #10 integrado; nueva revisión de Postman pendiente de ejecución.
