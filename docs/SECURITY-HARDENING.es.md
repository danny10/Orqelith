> **Corte vigente E6 (29/11/2026):** [Acta E1-R9 / E6](VALIDACION-E1-R9.es.md). 551/551 pruebas no SQL; auditorías NuGet/npm sin vulnerabilidades reportadas; Gitleaks del código limpio E5 y formato C# aprobados. Historial Git, CI remoto, CodeQL y producción pendientes. El corte del 25/11 es histórico.

> **Corte histórico (25/11/2026):** [Aceptación técnica y checklist de producción](ACCEPTANCE-2026-11-25.es.md). 225/225 pruebas automatizadas, cero fallidas u omitidas; auditorías NuGet/npm previas sin vulnerabilidades detectadas (antes del ajuste refresh). Este corte sustituye cifras y pendientes históricos contradictorios.

# Endurecimiento de seguridad — Tramavirel

[English](SECURITY-HARDENING.md). Candidato de integración para portafolio, no certificación de producción. Los resultados de CI son los de las ejecuciones reales, no los de esta documentación.

## Controles y límites

- Identidad ASP.NET Core, bloqueo de 5 fallos durante 15 minutos, MFA al login, JWT 15 min, inactividad 30 min y sesión absoluta 8 h. Refresh rotativo, hash del refresh en SQL y cookie HttpOnly/SameSite Strict para navegador; Secure con HTTPS en producción. El access token sigue accesible a JavaScript, por lo que CSP no sustituye la prevención XSS. JSON refresh es exclusivo de clientes no navegador en Development.
- Auth verifica sesión, estado de usuario, membresía, contexto y permisos. Clientes y Cobros validan con Auth y requieren contexto empresarial, también para Administrador Global. No confiar en un ID de empresa recibido del cliente. Los DTO limitan campos por rol. Los filtros EF no son SQL RLS: las pruebas de acceso cruzado son obligatorias.
- Límites globales por IP de conexión y proceso en las tres APIs, antes de autenticar. No se confía en X-Forwarded-For arbitrario. Configurar proxy confiable antes de publicar. Valores predeterminados: Auth 600, Clientes/Cobros 300 solicitudes por 60 s; sin cola. Auth mantiene políticas específicas (login 10, refresh 60 y contexto 30 por ventana de 60 s). Variables de entorno por servicio: `RateLimit__GeneralEnabled`, `RateLimit__GeneralPermitLimit`, `RateLimit__GeneralWindowSeconds`, `RateLimit__AuthPermitLimit`, `RateLimit__AuthWindowSeconds`, `RateLimit__RefreshPermitLimit`, `RateLimit__ContextPermitLimit`. 429 con ProblemDetails y Retry-After cuando esté disponible. Si Auth no puede verificar temporalmente una sesión, las APIs comerciales deniegan acceso con 503, no simulan revocación; 401/403 auténticos siguen siendo rechazo de autorización. Ajustar límites con mediciones, especialmente si hay NAT/proxy y varios clientes; no son distribuidos.
- Recuperación y activación inicial por contraseña: proveedor Identity independiente con vigencia 30 min. Confirmación de correo: 24 h. Los tokens de contraseña emitidos por el proveedor anterior dejan de servir; solicitar un enlace nuevo. No cambia el TOTP ni la duración de sesión.

## Protección del secreto MFA existente

Se protege `UsuarioToken.VALUE` exclusivamente para `AuthenticatorKey` y `RecoveryCodes` de Identity. El cifrado autenticado Data Protection está ligado a cuenta y propósito; no se puede reemplazar por un hash porque TOTP necesita su semilla. El almacén conserva el formato de Identity y la tabla; no hay nueva migración estructural. Los secretos existentes no se regeneran. La operación de datos es explícita, transaccional e idempotente. No se registran valores de secretos ni claves.

**Antes de cambiar datos:** detener las APIs de la copia de pruebas, respaldar la BD y el almacén de claves, comprobar la conexión efectiva de Auth (la variable `AUTH_DB_CONNECTION_STRING` prevalece sobre la configuración local). Usar una base SQL local independiente cuyo nombre empiece por `OrqelithAuth`. No usar la BD funcional en pruebas. Ejecutar con la misma cuenta de Windows y el mismo directorio de claves que usará Auth. En Development el directorio predeterminado es `%LOCALAPPDATA%\Orqelith\MfaKeys`; configurar `Security__MfaKeyDirectory` con una ruta absoluta externa al proyecto si se requiere aislamiento. Windows usa DPAPI de la cuenta actual; no compartir ni subir el key ring. Linux exige directorio privado 0700; antes de desplegar, proteger también las claves con almacenamiento cifrado o proveedor externo. En Production se requiere ruta explícita.

Desde la carpeta del paquete, tras compilar y aplicar las migraciones EF anteriores si faltan:

```powershell
$root = 'C:\dev\Orqelith'
# Nombre EXACTO de la base configurada en Auth para la copia aislada.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\PROTEGER_MFA.ps1 -Root $root -Database OrqelithAuthValidacion
# Solo después de respaldar y confirmar destino y key ring:
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\PROTEGER_MFA.ps1 -Root $root -Database OrqelithAuthValidacion -Apply
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\PROTEGER_MFA.ps1 -Root $root -Database OrqelithAuthValidacion
```

El comando de verificación reporta únicamente cantidades (código 2 = pendientes). No reescribe datos. La aplicación cifra los pendientes y verifica cada valor antes de confirmar; una repetición debe reportar cero pendientes. `MFA_ESTADO.sql` es una consulta de conteo opcional, nunca expone los secretos. Luego comprobar login TOTP de una cuenta existente, regeneración/uso de códigos de recuperación, alta MFA y reinicio completo de Auth. Una falla al descifrar no debe provocar reinicio de MFA ni contar como código incorrecto. **No arrancar la nueva versión con registros pendientes de proteger.**

Rollback: tras cifrar datos no basta revertir archivos. La versión anterior no entiende los valores cifrados; restaurar respaldo de BD compatible, código y key ring coordinadamente, con APIs detenidas. Guardar todas las claves históricas; no generar un key ring nuevo para intentar recuperar ciphertext. La copia del key ring debe estar protegida y accesible por la identidad correcta. No usar el mismo backup para borrar altas posteriores sin autorización.

### Actualizar una instalación local existente (sin el instalador del paquete)

El nuevo runtime rechaza los secretos heredados sin protección con el mensaje «Protección MFA pendiente de actualización» (HTTP 502 observado). No desactivar MFA ni regenerar códigos para resolverlo. Detener Auth y cualquier proceso que modifique identidades; respaldar la BD **después** de las migraciones EF pendientes (`BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM` y `RESTORE VERIFYONLY ... WITH CHECKSUM`) y respaldar el key ring efectivo en un directorio privado fuera de Git. Verificar que `AUTH_DB_CONNECTION_STRING`, `ConnectionStrings`, User Secrets y perfil de arranque apuntan exclusivamente al destino previsto. La herramienta solo admite Development, SQL local y una BD con prefijo `OrqelithAuth` que coincida exactamente con `ORQ_MFA_MIGRATION_DATABASE`. No habilitar este modo en un servidor público.

Desde `OrqelithAuth` de la instalación local a actualizar (ejemplo original; sustituir la BD por la de validación si corresponde):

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

Evidencia del 25/11/2026: la instalación original pasó de 2 registros pendientes a 2 protegidos y después 2 verificados, 0 pendientes. Se creó respaldo SQL y del key ring antes y después del cifrado, y se comprobó el login MFA existente. No fue necesario cambiar contraseñas, regenerar TOTP ni repetir migraciones EF. La prueba de restauración integral desde backup y los flujos de códigos de recuperación quedan como verificaciones separadas.

## CSP de Angular

La compilación `production` utiliza `index.production.html` con CSP restrictiva para scripts (`self`, sin unsafe-eval/unsafe-inline), conexiones same-origin, objetos bloqueados, sin fuentes externas. Estilos inline se permiten por compatibilidad con Angular Material; no significa scripts inline. Se deshabilita inlineCritical para evitar manejadores inline inyectados por el builder. El servidor de desarrollo normal no cambia; configuración `csp-review` añade CSP Report-Only (incluye WebSocket local de HMR). Para validar:

```powershell
cd frontend
npm.cmd run build -- --configuration production
npm.cmd start -- --configuration csp-review
```

En DevTools revisar Console y Network; verificar login, MFA, formularios, diálogos, tema, iconos, navegación y refresh. Report-Only no bloquea; HMR puede generar avisos. Verificar enforcement sirviendo el artefacto production con proxy same-origin y HTTPS, usando `frontend/docs/csp-headers.conf` como ejemplo. La cabecera `frame-ancestors` debe servirse por HTTP; una meta CSP no la aplica. No abrir CSP con `*` o `unsafe-eval` para ocultar problemas. No afirmar cumplimiento de CSP hasta probar navegador y servidor reales.

## Gitleaks y CodeQL / evidencia

`security.yml` ejecuta Gitleaks en refs descargadas (checkout completo) y árbol actual, con redacción; CodeQL analiza C#, y JS/TS si el frontend se publica. En repositorio privado, activar `ENABLE_CODEQL=true` solo si se tiene acceso a code scanning. GitHub Actions no recibe credenciales reales ni modifica remotos. Para escanear localmente, con Gitleaks instalado: `powershell.exe -NoProfile -File .\scripts\Scan-Secrets.ps1 -Root 'C:\Users\dex\Desktop\Orqelith_GitHub'`. Si detecta un secreto, rotarlo y revisar exposición/historial; no basta borrarlo del último commit. No se afirma que el historial remoto esté limpio. Revisar todas las refs/remotos relevantes antes de publicar.

`ci.yml` compila Release, ejecuta pruebas sin SQL, audita NuGet incluyendo transitivas y adjunta TRX/JSON. El job SQL opt-in (`workflow_dispatch`, `sql_tests=true`) usa SQL Server Developer descartable y credenciales de la ejecución; verifica el aislamiento con las pruebas de Auth, Clientes y Cobros. Verificar en Actions el commit exacto, resultados y artefactos; revisar omitidas, no considerar verde un job omitido. CodeQL y Gitleaks deben tener ejecución exitosa, no simplemente configuración presente. La rama protegida y required checks se configuran en GitHub tras el primer run satisfactorio. El repositorio publicable actual es backend-only; no hay evidencia CI de Angular hasta publicarlo y habilitar build/tests allí. Localmente ejecutar VALIDAR.ps1 y verificar CSP en navegador. Las pruebas locales del desarrollador suman 225/225; CI del commit final sigue pendiente.

## Aceptación de seguridad

- Probar IDOR/BOLA de organizaciones, personas, empresas cliente, cobros y pagos: ID ajeno, edición ajena, abono ajeno, ausencia de contexto, operador sin permiso, organización suspendida, revocación y cambio de contexto; comprobar que no haya efectos en datos ajenos.
- Probar 429 con un límite pequeño solo en copia aislada, restaurarlo; 503 por dependencia temporal no debe expulsar al usuario. Recuperación válida/expirada, confirmación independiente, secreto TOTP existente y reinicio de proceso.
- Ejecutar `VALIDAR.ps1 -SqlTests -DependencyAudit` con conexión de pruebas aislada. Revisar TRX y toda omisión. No publicar antes de superar estas verificaciones.

No se implementa WAF, RLS, SIEM, Redis, Key Vault ni despliegue productivo: son decisiones posteriores. Referencias: [ASP.NET Core rate limiting](https://learn.microsoft.com/aspnet/core/performance/rate-limit), [Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/introduction), [Angular security](https://angular.dev/best-practices/security), [Gitleaks](https://github.com/gitleaks/gitleaks), [CodeQL](https://docs.github.com/code-security/code-scanning).

Recuperación idempotente de refresh: [protocolo y riesgos residuales](HARDENING.es.md) y [evidencia](ACCEPTANCE-2026-11-25.es.md).
