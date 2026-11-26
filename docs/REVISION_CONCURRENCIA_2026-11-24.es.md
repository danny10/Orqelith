# Corrección de concurrencia del navegador — 24 de noviembre de 2026

## Base de trabajo
Entrega anterior aplicada y compilada, 125 pruebas backend y 16 Angular aprobadas por el usuario. Se reconstruyó el estado a partir de la exportación y el manifiesto de la entrega anterior (41/41 hashes). No se modifica el backend de producción, el contrato HTTP ni las migraciones. Postman conserva sus contratos.

## Sesiones
Una pestaña duplicada puede copiar el handle de sessionStorage y compartir la misma cookie HttpOnly. Antes cada instancia de Angular coordinaba solo sus peticiones locales. Ahora BrowserSessionLockService adquiere un Web Lock exclusivo por handle antes de enviar una operación que rote o borre la cookie; la espera incluye la recepción de la respuesta. RefreshService sigue coalesciendo peticiones dentro de la pestaña. AuthService usa el mismo mecanismo para restauración, renovación, login, cambio de contexto, MFA y cierre de la sesión actual. No se transmite ningún JWT por almacenamiento ni por mensajes entre pestañas. El monitor existente sigue siendo responsable de detectar revocación; no se añadió otro monitor.

El handle y el identificador lógico de sesión (sid) son marcadores, no credenciales; el backend no concede autorización por ellos. Se admite el marcador anterior (handle) para restaurar la sesión y luego se guarda sid. Se rechaza adoptar una sesión diferente durante la renovación. El backend conserva su transacción y rotación de un solo uso: no se relaja el rechazo de un refresh expirado/reutilizado. Los navegadores deben soportar Web Locks en contexto seguro (HTTPS, o localhost para desarrollo); si no existe, las operaciones que modifican la cookie fallan sin enviar peticiones inseguras.

La coordinación opera entre documentos del mismo origen que ejecutan esta versión; cerrar una pestaña en pleno intercambio de credenciales o perder la conexión tras la rotación no garantiza recuperar la respuesta. El cambio de contexto de una pestaña puede invalidar el contexto anterior de otra; no se sincronizan datos empresariales ni se relaja el rechazo de operaciones con contexto anterior. La recuperación de estos escenarios debe verificarse por separado si se requiere.

## Estilos
Se reutiliza la clase orq-data-table tanto para HTML como para Material, incluido el fondo de encabezado y la tipografía del ordenamiento. Se mejora el contraste de campos deshabilitados y el color de radios/checkboxes. No se duplican componentes.

## Pruebas dirigidas pendientes
- Angular: cola compartida, rechazo/liberación, navegador sin Web Locks, desuscripción, restauración de pestaña duplicada y comparación de sid; mantener regresión de los tests de refresh y almacenamiento.
- Backend: pruebas de rechazo de cookie vencida y expiración aislada; conservar la prueba SQL existente de rotación atómica. No hay cambios al backend productivo.
- Navegador: cerrar todas las pestañas antiguas, abrir una sesión nueva con MFA, duplicar dos veces y recargar las tres rápidamente. Deben continuar autenticadas, sin HTTP 401 de refresh. Consultar Network en cada pestaña; no compartir tokens. Revocar/cerrar y comprobar el monitor y cookie. Verificar encabezados de Mis sesiones y Organizaciones; revisar campos deshabilitados.
- Continuar pruebas empresariales, MFA por rol, vinculación y aislamiento pendientes. No repetir manualmente expiración, F5 individual ni renovación ya aprobados salvo regresión observable. No promover a original/GitHub antes de aceptación.

Validación local del paquete: hashes y sintaxis TypeScript; compilación Angular, tests y comportamiento Web Locks real deben verificarse en el entorno Windows del usuario.
