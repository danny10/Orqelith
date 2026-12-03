# Endurecimiento de seguridad — Tramavirel

[English](SECURITY-HARDENING.md). Los controles requieren configuración adecuada al entorno; no constituyen certificación de producción.

## Controles y límites

- Identidad ASP.NET Core, bloqueo de 5 fallos durante 15 minutos, MFA al login cuando está habilitado (obligatorio para Administrador Global antes de administrar organizaciones), JWT 15 min, inactividad 30 min y sesión absoluta 8 h. Refresh rotativo, hash del refresh en SQL y cookie HttpOnly/SameSite Strict para navegador; Secure con HTTPS en producción. El access token sigue accesible a JavaScript, por lo que CSP no sustituye la prevención XSS. JSON refresh es exclusivo de clientes no navegador en Development.
- Auth verifica sesión, estado de usuario, membresía, contexto y permisos. Clientes y Cobros validan con Auth y requieren contexto empresarial, también para Administrador Global. No confiar en un ID de empresa recibido del cliente. Los DTO limitan campos por rol. Los filtros EF no son SQL RLS: las pruebas de acceso cruzado son obligatorias.
- Límites globales por IP de conexión y proceso en las tres APIs, antes de autenticar. No se confía en X-Forwarded-For arbitrario. Configurar proxy confiable antes de publicar. Valores predeterminados: Auth 600, Clientes/Cobros 300 solicitudes por 60 s; sin cola. Auth mantiene políticas específicas (login 10, refresh 60 y contexto 30 por ventana de 60 s). Variables de entorno por servicio: `RateLimit__GeneralEnabled`, `RateLimit__GeneralPermitLimit`, `RateLimit__GeneralWindowSeconds`, `RateLimit__AuthPermitLimit`, `RateLimit__AuthWindowSeconds`, `RateLimit__RefreshPermitLimit`, `RateLimit__ContextPermitLimit`. 429 con ProblemDetails y Retry-After cuando esté disponible. Si Auth no puede verificar temporalmente una sesión, las APIs comerciales deniegan acceso con 503, no simulan revocación; 401/403 auténticos siguen siendo rechazo de autorización. Ajustar límites con mediciones, especialmente si hay NAT/proxy y varios clientes; no son distribuidos.
- Recuperación y activación inicial por contraseña: proveedor Identity independiente con vigencia 30 min. Confirmación de correo: 24 h. Los tokens de contraseña emitidos por el proveedor anterior dejan de servir; solicitar un enlace nuevo. No cambia el TOTP ni la duración de sesión.


El registro público está deshabilitado. Asignar una sucursal no concede permisos de negocio; pausar altas de un módulo no revoca operaciones existentes autorizadas. Las cuentas y el espacio personal son independientes de las membresías; las decisiones de aprobación no ejecutan pagos. Los pagos requieren idempotencia y persistencia transaccional. Consulta [autorización multiempresa](SECURITY-MULTITENANCY.es.md) y [API](API.es.md).

## Protección del secreto MFA existente

Se protege `UsuarioToken.VALUE` exclusivamente para `AuthenticatorKey` y `RecoveryCodes` de Identity. El cifrado autenticado Data Protection está ligado a cuenta y propósito; no se puede reemplazar por un hash porque TOTP necesita su semilla. El almacén conserva el formato de Identity y la tabla; no hay nueva migración estructural. Los secretos existentes no se regeneran. La operación de datos es explícita, transaccional e idempotente. No se registran valores de secretos ni claves.

**Antes de cambiar datos:** detener las APIs de la copia de pruebas, respaldar la BD y el almacén de claves, comprobar la conexión efectiva de Auth (la variable `TRAMAVIREL_AUTH_DB_CONNECTION_STRING` prevalece sobre la configuración local). Usar una base SQL local independiente cuyo nombre empiece por `OrqelithAuth`. No usar la BD funcional en pruebas. Ejecutar con la misma cuenta de Windows y el mismo directorio de claves que usará Auth. En instalaciones históricas, el directorio predeterminado de Development es `%LOCALAPPDATA%\Orqelith\MfaKeys`; las instalaciones nuevas pueden configurar su directorio privado según [SETUP](SETUP.es.md); configurar `Security__MfaKeyDirectory` con una ruta absoluta externa al proyecto si se requiere aislamiento. Windows usa DPAPI de la cuenta actual; no compartir ni subir el key ring. Linux exige directorio privado 0700; fuera de Development se exige `Security__DataProtectionCertificatePath` (PKCS#12 absoluto con clave privada) y `Security__DataProtectionCertificatePassword` desde configuración privada. El certificado protege las nuevas claves de ambos almacenes Auth. Windows mantiene DPAPI si no se configura certificado. No recifra claves previas ni cambia el discriminador de Identity. Conservar claves y certificados anteriores para recuperar datos; antes de producción verificar almacenamiento cifrado y restauración aislada.

El comando de verificación reporta únicamente cantidades (código 2 = pendientes). No reescribe datos. La aplicación cifra los pendientes y verifica cada valor antes de confirmar; una repetición debe reportar cero pendientes. Luego comprobar login TOTP de una cuenta existente, regeneración/uso de códigos de recuperación, alta MFA y reinicio completo de Auth. Una falla al descifrar no debe provocar reinicio de MFA ni contar como código incorrecto. **No arrancar la nueva versión con registros pendientes de proteger.**

Rollback: tras cifrar datos no basta revertir archivos. La versión anterior no entiende los valores cifrados; restaurar respaldo de BD compatible, código y key ring coordinadamente, con APIs detenidas. Guardar todas las claves históricas; no generar un key ring nuevo para intentar recuperar ciphertext. La copia del key ring debe estar protegida y accesible por la identidad correcta. No usar el mismo backup para borrar altas posteriores sin autorización.

### Actualizar una instalación local existente (sin el instalador del paquete)

El nuevo runtime rechaza los secretos heredados sin protección con el mensaje «Protección MFA pendiente de actualización» (HTTP 502). No desactivar MFA ni regenerar códigos para resolverlo. Detener Auth y cualquier proceso que modifique identidades; respaldar la BD **después** de las migraciones EF pendientes (`BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM` y `RESTORE VERIFYONLY ... WITH CHECKSUM`) y respaldar el key ring efectivo en un directorio privado fuera de Git. Verificar que `TRAMAVIREL_AUTH_DB_CONNECTION_STRING`, `ConnectionStrings`, User Secrets y perfil de arranque apuntan exclusivamente al destino previsto. La herramienta solo admite Development, SQL local y una BD con prefijo `OrqelithAuth` que coincida exactamente con `ORQ_MFA_MIGRATION_DATABASE`. No habilitar este modo en un servidor público.

Desde `OrqelithAuth` de la instalación local a actualizar (usar exclusivamente la base autorizada y su conexión efectiva):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ORQ_MFA_MIGRATION_DATABASE = 'OrqelithAuthDb'
dotnet run --launch-profile http -- --verify-mfa-secrets
# Solo con destino confirmado y respaldos verificados:
dotnet run --launch-profile http -- --protect-mfa-secrets
if ($LASTEXITCODE -ne 0) { throw 'Proteccion MFA no completada' }
dotnet run --launch-profile http -- --verify-mfa-secrets
if ($LASTEXITCODE -ne 0) { throw 'Verificacion MFA no completada' }
Remove-Item Env:ORQ_MFA_MIGRATION_DATABASE -ErrorAction SilentlyContinue
```

La primera verificación puede devolver código 2 si quedan filas pendientes. La segunda debe devolver `pendientes=0`, con el número esperado de registros verificables (no necesariamente usuarios). Respaldar nuevamente el key ring resultante; conservar todas las claves históricas y los respaldos SQL en almacenamiento privado con acceso restringido. Arrancar Auth con la misma identidad/configuración de claves y comprobar el login con el autenticador existente. No copiar secretos, archivos de claves, códigos de recuperación ni respaldos a GitHub. En producción remota se requiere un procedimiento de migración offline específico, probado en staging; la herramienta local no autoriza esa operación.

La restauración SQL y MFA se verificó en bases aisladas con DPAPI de la misma cuenta Windows; no acredita restauración en otro equipo. El consumo de códigos MFA y su auditoría se verificaron posteriormente.

## Segundo factor y recuperación MFA

`POST /api/auth/mfa/recovery-codes` requiere una sesión autenticada, contraseña y TOTP vigente (`password`, `codigo`); en transporte navegador también se valida la credencial refresh. Devuelve diez códigos de 128 bits, representados por 32 caracteres hexadecimales, en `codigos`. Solo se almacenan hashes; generar un conjunto reemplaza el anterior. No guardar los códigos en logs ni repositorios. Cada código de recuperación puede utilizarse una sola vez en `codigoMfa` durante el login; no sustituye la contraseña. La generación, consumo y bloqueo están protegidos por transacción y bloqueo de cuenta. Los TOTP consumidos se registran con HMAC y retención de 180 segundos; reutilizarlos devuelve rechazo. No desactivar MFA del Global. La configuración y pruebas específicas de recuperación se realizan en cuentas de prueba aisladas.

El evento `MFA_RECOVERY_CODE_USED` se guarda con el consumo en la transacción existente; incluye actor, fecha UTC y correlación, no credenciales. Un fallo de auditoría revierte el consumo; no se emite sesión. La auditoría registra el consumo incluso si el acceso posterior se deniega; no equivale a login exitoso. El evento se presenta en la auditoría administrativa y no requiere correo. La regresión específica aprobó consumo, TOTP normal, inválidos, replay, concurrencia y rollback en SQL; ver [pruebas](TESTING.es.md).

## CSP de Angular

La compilación `production` utiliza `index.production.html` con CSP restrictiva para scripts (`self`, sin unsafe-eval/unsafe-inline), conexiones same-origin, objetos bloqueados, sin fuentes externas. Estilos inline se permiten por compatibilidad con Angular Material; no significa scripts inline. Se deshabilita inlineCritical para evitar manejadores inline inyectados por el builder. El servidor de desarrollo normal no cambia; configuración `csp-review` añade CSP Report-Only (incluye WebSocket local de HMR). Para validar:

```powershell
cd frontend
npm.cmd run build -- --configuration production
npm.cmd start -- --configuration csp-review
```

En DevTools revisar Console y Network; verificar login, MFA, formularios, diálogos, tema, iconos, navegación y refresh. Report-Only no bloquea; HMR puede generar avisos. Verificar enforcement sirviendo el artefacto production con proxy same-origin y HTTPS, usando `frontend/docs/csp-headers.conf` como ejemplo. La cabecera `frame-ancestors` debe servirse por HTTP; una meta CSP no la aplica. No abrir CSP con `*` o `unsafe-eval` para ocultar problemas. No afirmar cumplimiento de CSP hasta probar navegador y servidor reales.

## Gitleaks y CodeQL / evidencia

`security.yml` ejecuta Gitleaks en refs descargadas (checkout completo) y árbol actual, con redacción; CodeQL analiza C#, y JS/TS del frontend cuando el análisis está habilitado. En repositorio privado, activar `ENABLE_CODEQL=true` solo si se tiene acceso a code scanning. GitHub Actions no recibe credenciales reales ni modifica remotos. Para escanear localmente, desde la raíz del repositorio con Gitleaks instalado: `powershell.exe -NoProfile -File .\scripts\Scan-Secrets.ps1 -Root (Get-Location).Path`. Si detecta un secreto, rotarlo y revisar exposición/historial; no basta borrarlo del último commit. El alcance del escaneo corresponde a las referencias descargadas en cada ejecución. Revisar todas las refs/remotos relevantes antes de publicar.

`ci.yml` compila Release, ejecuta pruebas sin SQL, audita NuGet incluyendo transitivas y adjunta TRX/JSON. El job SQL automático en push y pull request (manual con `workflow_dispatch`, `sql_tests=true`) usa SQL Server Developer descartable y credenciales de la ejecución; verifica el aislamiento con las pruebas de Auth, Clientes y Cobros. Verificar en Actions el commit exacto, resultados y artefactos; revisar omitidas, no considerar verde un job omitido. CodeQL y Gitleaks deben tener ejecución exitosa, no simplemente configuración presente. La rama protegida y required checks se configuran en GitHub tras el primer run satisfactorio. El repositorio incluye backend y Angular. Los resultados de compilación, pruebas y escaneos CI se registran por commit en [Pruebas](TESTING.es.md). En desarrollo local, seguir [la guía de pruebas](TESTING.es.md) y verificar CSP en navegador.

## Aceptación de seguridad

- Probar IDOR/BOLA de organizaciones, personas, empresas cliente, cobros y pagos: ID ajeno, edición ajena, abono ajeno, ausencia de contexto, operador sin permiso, organización suspendida, revocación y cambio de contexto; comprobar que no haya efectos en datos ajenos.
- Probar 429 con un límite pequeño solo en copia aislada, restaurarlo; 503 por dependencia temporal no debe expulsar al usuario. Recuperación válida/expirada, confirmación independiente, secreto TOTP existente y reinicio de proceso.
- Ejecutar los procedimientos de [pruebas](TESTING.es.md) con conexión de pruebas aislada. Revisar TRX y toda omisión. No publicar antes de superar estas verificaciones.

No se implementa WAF, RLS, SIEM, Redis, Key Vault ni despliegue productivo: son decisiones posteriores. Referencias: [ASP.NET Core rate limiting](https://learn.microsoft.com/aspnet/core/performance/rate-limit), [Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/introduction), [Angular security](https://angular.dev/best-practices/security), [Gitleaks](https://github.com/gitleaks/gitleaks), [CodeQL](https://docs.github.com/code-security/code-scanning).

Recuperación idempotente de refresh: protocolo y riesgos residuales.

## Transporte, recuperación de entrega y operación de sesiones

## Transporte de sesión
Angular utiliza el proxy del mismo origen y `X-Orqelith-Session` (identificador aleatorio no secreto), con `withCredentials`. Auth entrega el refresh únicamente en una cookie HttpOnly, SameSite=Strict y Secure en producción; el campo JSON se mantiene vacío por compatibilidad. El JWT de acceso de 15 minutos permanece en memoria; sessionStorage/localStorage conservan identificadores y manejadores no secretos, no credenciales. Se elimina el almacenamiento anterior y se requiere login inicial. No es una defensa completa contra XSS: un script del origen puede usar el access token o hacer solicitudes. La sesión conserva 30 min de inactividad y 8 h absolutas. MFA es obligatorio para el Administrador Global y se verifica al iniciar sesión cuando está habilitado; el cambio de organización no requiere otro código durante una sesión válida.

En producción configurar HTTPS extremo a extremo o terminación TLS y forwarded headers **solo de proxies de confianza**; publicar frontend y Auth bajo el mismo origen. Configurar `BrowserSession__AllowedOrigins__0=https://<origen-real>` y no habilitar transporte de body de desarrollo. El gateway debe quitar Cookie y Set-Cookie en rutas ajenas a Auth (la cookie __Host- tiene Path=/) y no registrar credenciales ni cabeceras sensibles. No abrir CORS a orígenes arbitrarios. Las operaciones de cookie requieren header personalizado y origen permitido cuando está presente; Fetch Metadata rechaza cross-site y same-site de distinto origen. Postman sin cookie y por body funciona únicamente en Development. La colección incluye casos de cookie por separado. No compartir entornos exportados después de probar.

Las pestañas que comparten el mismo manejador se coordinan mediante Web Locks. Una destrucción de la página puede cancelar la entrega HTTP después de confirmar la rotación SQL. La corrección de recuperación de entrega, conserva un identificador aleatorio de operación en almacenamiento de navegador (no JWT ni refresh ni prueba secreta). Login establece una segunda cookie HttpOnly/SameSite Strict/Secure en HTTPS. Ante un reintento de la misma operación dentro de 15 segundos, Auth deriva de forma determinista el sucesor con HMAC de propósito separado y exige que el hash exacto exista, siga activo y corresponda a la misma sesión, usuario, contexto, MFA y vigencia. No se reactiva el token revocado ni se crea otra rotación para esa entrega. Una prueba distinta, otro identificador, sucesor revocado o vencido, o transporte JSON de Development con un token usado, se rechazan. Se vuelve a validar membresía y bloqueo. La ventana no amplía 15 min/30 min/8 h ni cuenta como actividad. Se debe iniciar sesión una vez tras instalar para establecer la cookie nueva. Un atacante que capture ambas cookies y el identificador exacto podría repetir esa misma entrega dentro de la ventana: no equivale a vinculación criptográfica al dispositivo. TLS, CSP, restricción de origen y no registrar cabeceras sensibles siguen siendo obligatorios. Auth utiliza `Jwt:RefreshDeliveryKey` cuando está configurada y deriva una subclave con separación de propósito; en modo HS256 sin secreto independiente utiliza `Jwt:Key`. La transición RS256 exige el secreto de entrega independiente, exclusivo de Auth. Fuera de la ventana o ante revocación/expiración se falla de forma segura. No se afirma recuperación de todas las interrupciones posibles (por ejemplo, cambio de contexto interrumpido).

## Rate limit y señales de seguridad
`RateLimit__AuthPermitLimit=10`, `RateLimit__RefreshPermitLimit=60`, `RateLimit__ContextPermitLimit=30`, `RateLimit__AuthWindowSeconds=60` son valores iniciales configurables por IP por instancia; ajustar con carga real, NAT y proxy confiable. El bloqueo Identity de cinco fallos es adicional y persiste en SQL. La serialización por cuenta usa sp_getapplock en SQL Server. En despliegues distribuidos configurar también límites en gateway; no confiar en IP enviada directamente por el cliente.

Eventos estructurados `ACCOUNT_LOCKED` y `REFRESH_REUSE_REJECTED` pueden alimentar el monitor de seguridad. Propuesta inicial: alertar por múltiples cuentas bloqueadas en 10 minutos, reutilizaciones repetidas de refresh, picos de 401/403/429 o fallos de auditoría. Correlacionar sin registrar tokens ni secretos. El proyecto no configura un receptor de alertas externo ni un SIEM: configurar y probar en el destino.

## Retención y dependencias
Propuesta de retención sujeta a política legal y empresarial: auditoría administrativa en línea 365 días; archivo protegido según contrato, litigios y privacidad. Revisar mensualmente, restringir lectura, cifrar backups y comprobar restauración. `scripts/audit-retention-report.sql` cuenta registros de auditoría, tokens expirados, recuperación, idempotencia y Outbox en la base seleccionada. El umbral de 365 días es de revisión, no autorización de borrado. Mantener historial de pagos, claves de idempotencia y eventos de conciliación; eliminar estos registros podría permitir duplicados o romper la conciliación. La cola de recuperación conserva su caducidad de 30 minutos. Por decisión aprobada para el alcance local, la eliminación automática de registros queda diferida. No activar purgas sin aprobación de política, archivo, respaldo y pruebas. Limitar logs operativos según necesidades de seguridad y minimización; nunca guardar contraseñas, tokens o secretos MFA.

CI de backend y Dependabot incorporados/actualizados; la validación local puede ejecutar npm audit y auditoría NuGet. No confundir ausencia de hallazgos de un análisis con ausencia de vulnerabilidades. Usar secretos de entorno/user-secrets o gestor de secretos; rotar los expuestos; no publicar archivos privados.

## UI y arquitectura
Componentes compartidos para iconos, paginación, estados, carga, notificaciones y confirmación; formularios tipados en ficha; filtros con debounce, tamaño de página persistido, accesibilidad de foco y movimiento reducido, SVG propio y tema Emerald. Contratos de organizaciones tipados, separación de DTO de lectura limitada y administrativo, autorización central, RowVersion y auditoría transaccional. No se alteran las migraciones previas por el transporte cookie. Las migraciones empresariales se incluyen en la solución.

## Verificación
Ejecuta los comandos de la [guía de pruebas](TESTING.es.md) en una copia aislada con .NET 10 y Node compatible según la [guía de instalación](SETUP.es.md). Ejecutar SQL tests con conexión de prueba local, nunca bases ajenas ni bases de negocio. Verificar migración y snapshot, lint, build, Vitest y xUnit; ejecutar colección y pruebas manuales con dos organizaciones, global/admin/operador y sesiones independientes. Probar HTTPS real y observar flags de cookie sin copiar su valor. No publicar hasta pasar. La revisión estática del paquete no sustituye estas pruebas.

### Actividad y caducidad

`POST /api/auth/session/activity` registra interacción del usuario; listados automáticos, `session/validate` y `refresh` no extienden la inactividad. El cliente podría simular actividad, por lo que el máximo absoluto de 8 horas sigue siendo obligatorio. La migración `20261123010000_DuracionSesiones` añadió `INICIO_SESION_UTC` y `ULTIMA_ACTIVIDAD_UTC`; las sesiones anteriores sin valores válidos requieren iniciar sesión de nuevo.

## Recuperación y límites del entorno local

La recuperación persiste solicitudes en `PasswordRecoveryRequest`, dentro de Auth, mediante la migración ampliativa `20261201100000_DurablePasswordRecovery`. La respuesta HTTP 202 se produce tras el commit de una solicitud cifrada, antes de buscar la cuenta o contactar SMTP; si la cola no está disponible o alcanza 64 entradas, la respuesta es 503 sin distinguir cuentas existentes. El worker procesa únicamente cuentas activas y confirmadas. No se guardan tokens de recuperación en la cola. Los correos se protegen con el directorio persistente de claves de Auth (`Security:MfaKeyDirectory`) y un propósito criptográfico distinto de MFA. Preserva ese directorio, sus ACL, la cuenta Windows y el respaldo cifrado. No modificar el anillo de Identity.

La reserva de procesamiento dura cinco minutos y se reclama mediante actualización condicional. Los fallos de SMTP se reintentan hasta cinco intentos, con espera exponencial acotada; la solicitud expira a los 30 minutos y se depura también si el envío está deshabilitado. SMTP no participa en la transacción SQL: una caída tras enviar y antes de confirmar puede causar un segundo correo; no se garantiza exactamente una entrega. El usuario puede volver a solicitar recuperación tras agotar intentos o vencer la solicitud. Los tokens Identity mantienen su vigencia de 30 minutos; no se modifica el contrato. Correo permanece deshabilitado por defecto. La prueba aislada verificó SMTP local sin STARTTLS y recuperación; el proveedor externo y STARTTLS quedan aplazados.

## Transición JWT y rotación de claves

La configuración compartida admite HS256 heredado y RS256. Solo Auth firma; Clientes y Cobros no reciben la clave privada ni el secreto de renovación. `Jwt:SigningAlgorithm`, `Jwt:RsaSigningKeyId`, `Jwt:RsaPrivateKey` (PKCS#8 DER base64), `Jwt:RsaPublicKeys:<kid>` (SPKI DER base64), `Jwt:AcceptLegacyUntilUtc` y `Jwt:RefreshDeliveryKey` son opciones de configuración. El algoritmo y el tipo de clave se vinculan explícitamente durante la coexistencia; no se descarga ninguna clave indicada por un token. Se conserva el JWT de 15 minutos, el margen de reloj existente de un minuto, los límites de sesión, MFA, la revocación y los claims. Auth genera sucesores de renovación con un secreto nuevo e independiente; solo para recuperar un sucesor ya confirmado bajo la clave anterior se permite el cálculo antiguo durante la coexistencia, dentro de la ventana original de 15 segundos y las mismas comprobaciones de sesión. No se vuelve a activar un token revocado.

**Validación local solamente, después de aprobar el paquete y las pruebas aisladas.** El modo `Existing` del arranque y la instalación limpia existente siguen siendo compatibles con HS256; no cambian las claves automáticamente. Los scripts RSA se restringen a `Orqelith_Validacion` y mantienen material privado cifrado por DPAPI fuera del repositorio, bajo `%LOCALAPPDATA%\Orqelith\JwtKeysValidacion`. No modifican User Secrets compartidos, GitHub ni bases. Ejecutar desde la raíz de Validación, con Node y .NET aprobados, tras comprobar migraciones y detener únicamente los tres procesos de Validación:

```powershell
.\scripts\PREPARAR_JWT_RS256_VALIDACION.ps1 -Kid rsa-v1
# Introducir la confirmación local. No copiar los archivos privados al chat.
$deadline = [DateTime]::UtcNow.AddMinutes(40).ToString('yyyy-MM-ddTHH:mm:ssZ')
.\scripts\INICIAR_VALIDACION.ps1 -JwtMode Prepare -JwtKid rsa-v1 -JwtAcceptedKids rsa-v1 -JwtLegacyUntilUtc $deadline
```

Comprobar readiness y JWT HS256 existente en las tres APIs. Detener las tres APIs de Validación y, manteniendo el mismo `$deadline` (con más de 16 minutos restantes), ejecutar:

```powershell
.\scripts\INICIAR_VALIDACION.ps1 -JwtMode Transition -JwtKid rsa-v1 -JwtAcceptedKids rsa-v1 -JwtLegacyUntilUtc $deadline
```

Comprobar refresh y emisión RS256 sin nuevo login para sesiones vigentes, HTTP/SignalR en todos los servicios, revocación y aislamiento. No prolongar innecesariamente el plazo de coexistencia (los scripts limitan la ventana local a una hora). Tras la fecha límite y al menos 16 minutos desde la última emisión HS256, detener y arrancar nuevamente solo las APIs de Validación:

```powershell
.\scripts\INICIAR_VALIDACION.ps1 -JwtMode Final -JwtKid rsa-v1 -JwtAcceptedKids rsa-v1
```

Verificar que tokens HS256, algoritmos no aprobados y `kid` desconocidos se rechazan y que las sesiones aún vigentes renuevan normalmente. El modo Final sobrescribe la clave simétrica efectiva solo en los procesos de Validación; la retirada de secretos compartidos almacenados por otras copias requiere revisión separada. Ejecutar los servicios con perfiles de secretos aislados antes de producción. No incluir material privado, tokens ni dumps de configuración en evidencias.

Rotación RSA posterior: generar un nuevo `kid` con el script de preparación (conserva el secreto de renovación), iniciar modo Final con el `kid` anterior activo y ambos públicos aceptados, verificar readiness; después reiniciar con el nuevo activo y ambos aceptados. Tras al menos 16 minutos desde la última emisión con el anterior, reiniciar con solo el nuevo público. No borrar archivos históricos sin autorización. Reversión: conservar claves y configuración privadas; antes de retirar HS256 puede recuperarse temporalmente el modo de coexistencia; después, preferir corregir hacia adelante con la clave RSA anterior aún confiable. Nunca reactivar una clave comprometida. La transición HS256/Dual/Final se verificó en hosts y bases aisladas de Windows; no se activó RS256 en Validación ni se acredita ejecución de todos los scripts de rotación en producción.

## Correo y activación administrativa

No se requiere SMTP ni Mailpit para instalar Tramavirel. El adaptador `SmtpEmailDelivery` existe, pero la configuración `Mail:SecurityFlowsEnabled` es false por defecto; la entrega SMTP local y recuperación de contraseña se validaron en un entorno aislado. El proveedor externo y STARTTLS no se han validado y quedan aplazados. No activar esta opción en la instalación de trabajo para repetir pruebas. La creación inicial Global se realiza offline; las altas empresariales y personales utilizan activación administrativa (`enviarInvitacion=false`), contraseña inicial y cambio obligatorio. Envío de confirmación, reenvío y recuperación devuelven rechazo con correo deshabilitado. El endpoint de confirmación valida tokens Identity existentes; un token inválido devuelve 401. No inventar tokens ni modificar SQL. La futura habilitación de correo necesita proveedor, configuración privada, TLS, verificación de remitente y pruebas end-to-end; no forma parte de esta instalación. `--dev-confirm-email` es una utilidad offline exclusiva de Development, no un endpoint público, ni un requisito del flujo nuevo.
