# Revisión candidata — 24 de noviembre de 2026

Solo Orqelith_Validacion. Esta revisión sustituye la obligatoriedad histórica de MFA para Administrador Empresa: Global sigue obligatorio; usuarios no globales pueden configurar MFA voluntariamente. Activar/desactivar revoca sesiones y exige nuevo login; desactivar exige contraseña y TOTP. No cambia el esquema SQL. Los códigos y secretos no deben compartirse.

Angular mantiene access JWT en memoria y utiliza cookie HttpOnly para refresh. sessionStorage conserva únicamente el identificador de transporte de pestaña. El navegador transmite cookie automáticamente; no se lee desde JS. Se conserva SameSite Strict, Secure en producción y controles de origen existentes. El DTO permite cuerpo vacío y el servidor exige la credencial correspondiente al transporte. El cliente centraliza la renovación y deriva al login ante rechazo definitivo. Pendiente validar concurrencia entre pestañas, expiración, logout, CSRF y despliegue HTTPS real.

Vinculación de cuenta existente: correo y bandera de vinculación; no nombre, contraseña, invitación activa ni propiedades desconocidas. Frontend normaliza el payload y backend valida independientemente. No modifica la cuenta vinculada.

Se reutilizan componentes de provisión, paginación, iconos, estado y estilos compartidos; filtros integrados, tablas más uniformes, registro de locale es-CO y mitigación de renderizado eliminando animación de entrada. La causa de desaparición visual no está demostrada: repetir navegación antes de aprobar.

Pruebas nuevas candidatas: transporte cookie, validación de provisión, políticas MFA, renovación compartida y almacenamiento. No se han ejecutado dotnet ni Angular aquí. Ejecutar compilación, lint y pruebas; luego verificar en navegador y Postman grupo 15 manual (revocación disruptiva). Los grupos anteriores de MFA inicial siguen aplicando si el usuario decide activarlo. No promover a original/GitHub hasta aceptación. No modificar bases ajenas a la validación.
