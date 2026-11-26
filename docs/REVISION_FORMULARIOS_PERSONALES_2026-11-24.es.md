# Revisión de formularios y perfil personal — 24/11/2026

## Alcance
- Alta de organización en tres pasos, con tarjetas de administradores y una única transacción final.
- Al menos un administrador nuevo, sin vinculación de cuentas existentes en el alta.
- Identidad personal única en `Usuario`, no duplicada por membresía. Primer nombre/apellido, país y tipo/número de documento obligatorios en altas nuevas; segundo nombre/apellido, sexo, fecha de nacimiento, teléfono y residencia opcionales. Campos anteriores conservados; ningún dato personal se inventa en cuentas antiguas.
- Razón social, país, tipo y número de identificación requeridos para crear organizaciones. Las organizaciones antiguas pueden editarse sin completar retroactivamente todos esos datos.
- Confirmación de contraseña para altas administrativas: con invitación ambos valores pueden estar vacíos; sin invitación son obligatorios; si se proporciona uno, deben coincidir. El backend también valida la coincidencia; solo Identity procesa la contraseña, la confirmación no se almacena ni se audita. Las reglas visuales reflejan `Program.cs` (12 caracteres, 4 distintos, mayúscula, minúscula, número y símbolo, máximo 128 en el DTO). No se modifica la configuración de Identity.
- Formulario personal compartido entre alta de administradores, alta de usuarios y edición de identidad. Mi perfil muestra los nuevos datos y permanece de solo lectura. Un administrador empresarial no edita administradores ni identidades compartidas; se conserva el control existente de membresías.
- Los catálogos sin red usan ISO 3166/4217 de pycountry, nombres españoles de Babel y zonas IANA de zoneinfo. Las regiones proceden de ISO 3166-2; ciudad permanece texto libre validado (no hay catálogo mundial de municipios verificado). Idiomas: lista inicial de locales habituales y preservación de valores existentes. Select nativo, con búsqueda por teclado del navegador; no es un buscador remoto.
- Buscar y Limpiar agrupados; componentes compartidos y diseño Emerald.

## Persistencia y auditoría
Migración `20261124020000_PerfilPersonalUsuario` añade 13 columnas anulables en `dbo.Usuario` y el índice único filtrado `IX_Usuario_Documento`. Unicidad por país emisor, tipo y documento normalizado. Los campos opcionales no se inventan ni se replican en Clientes/Cobros. La auditoría existente registra actor, fecha, operación y campos personales modificados, sin incorporar el documento, fecha de nacimiento o dirección al historial de valores; nombre/correo/teléfono conservan la auditoría anterior. Solo Global puede consultar el historial. La contraseña y confirmación nunca forman parte de la auditoría.

## Aplicación local
Detener solo los procesos Orqelith, ejecutar `APLICAR.ps1` primero sin `-Apply`, después con `-Apply`. `VALIDAR_CAMBIOS.ps1` compila, comprueba snapshot y ejecuta pruebas dirigidas en SQL aislado y Angular. Solo si pasa, `MIGRAR_VALIDACION.ps1` verifica localhost/OrqelithAuthValidacion, última migración previa y copia de seguridad COPY_ONLY con CHECKSUM, verifica la copia y aplica exclusivamente esta migración. Clientes, Cobros y las bases ajenas a esta migración no se modifican. Conservar el backup de código y el .bak. No ejecutar Down después de registrar perfiles: descartaría los nuevos campos; evaluar restauración SQL del backup por separado si se requiere rollback.

## Pruebas pendientes
1. Abrir Nueva organización; avanzar con campos vacíos; verificar errores por campo. Seleccionar tipo de identificación, país y región. Completar datos ficticios.
2. Agregar dos administradores, comprobar quitar sin bajar de uno y que los datos se conservan al navegar/contraer. Verificar nacimiento y sexo opcionales, fecha futura rechazada, correo/documento repetido y contraseñas diferentes. Enviar invitación permite ambos campos de contraseña vacíos. Sin invitación deben coincidir y cumplir la política.
3. Revisar datos en paso 3 sin mostrar contraseñas y guardar una sola vez. Verificar una organización, dos usuarios, dos membresías, perfil personal y auditoría en SQL. Probar rollback de documento duplicado. No registrar datos personales reales para pruebas.
4. Crear operador, editar datos autorizados, comprobar Mi perfil y que Administrador Empresa no pueda editar administradores ni identidades compartidas. Verificar historial solo Global. Continuar las pruebas empresariales pendientes de asignación, estados, MFA por rol y aislamiento.

## Límites de la entrega
No se modifica la implementación de login, MFA, cookies HttpOnly, rotación ni Web Locks. El caso abrir una ruta en una pestaña completamente nueva (distinto de duplicar una pestaña) sigue pendiente de una corrección de autenticación independiente. No se modifica la recuperación de contraseña ni el perfil de autoservicio. No hay catálogo mundial de ciudades ni verificación documental contra autoridades. La compilación real de Angular/.NET 10 y SQL debe realizarse en el equipo de validación antes de aceptar. No promover a original/GitHub todavía.
