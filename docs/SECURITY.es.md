# Seguridad y autorización

Especificación vigente: [Endurecimiento](SECURITY-HARDENING.es.md), [administración de organizaciones](API.es.md), [aislamiento multiempresa](SECURITY-MULTITENANCY.es.md).

La guía vigente explica Identity, autorización, cookies, actualización de datos MFA, sesiones, CSP, rate limit, análisis de dependencias y secretos y evidencia de pruebas. El registro público permanece deshabilitado y el acceso comercial exige contexto de organización. No constituye certificación de despliegue.

## Controles de sesión y autorización

JWT 15 minutos, inactividad 30 minutos, sesión absoluta 8 horas; MFA obligatorio para Global y al iniciar sesión cuando está habilitado. Refresh HttpOnly rotativo y token de acceso en memoria. Cada servicio valida contexto y permisos; la asignación de sucursal no eleva privilegios. Las altas de módulos se pueden pausar sin revocar operaciones existentes autorizadas. Cuentas personales y espacio privado separados de membresías. Operaciones de aprobación no ejecutan pagos. Los pagos exigen idempotencia y persistencia transaccional. Ver [pruebas](TESTING.es.md). Se realizan auditorías de dependencias y detección de secretos; consulta los resultados de la revisión correspondiente. Las cabeceras y la configuración de producción requieren comprobación en su entorno de destino; rate limits deben ajustarse antes de producción para evitar falsos positivos.

## Validación criptográfica JWT

Los tres microservicios utilizan la configuración compartida
de OrqelithCommon. El modo local heredado restringe firma y validación a HS256. RS256 se activa con un conjunto de claves públicas y selección exacta por `kid`; la aceptación temporal de HS256 exige una fecha límite UTC. Tras el cambio los validadores utilizan solo claves públicas. Las pruebas cubren HS256 y RS256, algoritmos inválidos, claves desconocidas, rotación y compatibilidad de renovación. Las pruebas automatizadas de transición están incluidas en la validación local; la activación real de RS256 permanece diferida. Consulta [el procedimiento de transición](SECURITY-HARDENING.es.md#transición-jwt-y-rotación-de-claves).

## Auditoría de códigos de recuperación MFA

El consumo correcto de un código de recuperación genera `MFA_RECOVERY_CODE_USED` en la auditoría Auth, con identificador de usuario, fecha UTC y correlación. El consumo y evento se guardan en la misma transacción; un fallo de persistencia revierte ambos y no emite sesión. No registra el código, hash ni tokens. TOTP normal, inválidos y reutilizados no generan el evento. No requiere SMTP; las pruebas específicas PF-04 están documentadas en [pruebas](TESTING.es.md).

## Correo y activación administrativa

No se requiere SMTP ni Mailpit para instalar Tramavirel. El adaptador `SmtpEmailDelivery` existe, pero la configuración `Mail:SecurityFlowsEnabled` es false por defecto; la entrega SMTP local y recuperación de contraseña se validaron en un entorno aislado. El proveedor externo y STARTTLS no se han validado y quedan aplazados. No activar esta opción en la instalación de trabajo para repetir pruebas. La creación inicial Global se realiza offline; las altas empresariales y personales utilizan activación administrativa (`enviarInvitacion=false`), contraseña inicial y cambio obligatorio. Envío de confirmación, reenvío y recuperación devuelven rechazo con correo deshabilitado. El endpoint de confirmación valida tokens Identity existentes; un token inválido devuelve 401. No inventar tokens ni modificar SQL. La futura habilitación de correo necesita proveedor, configuración privada, TLS, verificación de remitente y pruebas end-to-end; no forma parte de esta instalación. `--dev-confirm-email` es una utilidad offline exclusiva de Development, no un endpoint público, ni un requisito del flujo nuevo.
