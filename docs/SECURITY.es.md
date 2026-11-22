# Seguridad, multiempresa y riesgos restantes

[English](SECURITY.md)

## Controles implementados

- ASP.NET Core Identity (hash de contraseñas, bloqueo por intentos), JWT firmado con emisor/audiencia/expiración, refresh rotativo y sesiones identificadas por `sid`.
- MFA TOTP, roles `AdministradorGlobal`, `AdministradorEmpresa`, `Operador`, membresías, permisos y contexto `org_id`.
- Auth valida sesiones y claims; Clientes y Cobros consultan a Auth y deniegan acceso si la validación falla. Un token sin contexto no autoriza operaciones organizacionales.
- Los repositorios restringen visibilidad y mutaciones al contexto autorizado. Solicitar registros de otra organización produce `404` en los flujos verificados.
- Rate limiting en **endpoints públicos de Auth**; no se afirma que cubra todas las APIs.
- SignalR: agrupación por organización, mensajes mínimos, revalidación antes de entrega, cierre periódico de conexiones revocadas.
- Serilog y manejo de errores; SQL EF migrations y operaciones financieras transaccionales.

## Pendientes para uso en producción (no confundir con publicar GitHub)

1. Revisar **CORS de Auth** y orígenes Angular de producción; no asumir que CORS sustituye autenticación.
2. Extender/verificar límites de solicitud por endpoint y por detrás de proxy confiable.
3. HTTPS/TLS, configuración de encabezados seguros y cifrado entre servicios en despliegue real.
4. Secretos por variables seguras/gestor de secretos; redacción de logs y trazas sin JWT/PIN/MFA/contraseñas.
5. Auditoría NuGet directa/transitiva con avisos vigentes. Dependencias no se actualizan sin razón ni revisión de compatibilidad.
6. Regresión `401/403/404` y aislamiento A/B de los **nuevos listados POST**, más instalación limpia y CI desde un clon nuevo.
7. Pruebas de carga, resiliencia, revocaciones concurrentes y revisión independiente antes de procesar datos reales.

## Qué excluir del repositorio

`**/appsettings.Development.json`, `.env`, secretos, archivos Postman reales, `bin/`, `obj/`, `.vs/`, bases, respaldos, logs, certificados y tokens. Usar `postman_environment.example` y los ejemplos de `appsettings` vacíos. **Nunca** guardar la clave JWT de la máquina local en el historial Git.

**Límite de afirmaciones:** pruebas funcionales satisfactorias de SignalR y aislamiento no equivalen a certificación de seguridad de producción.

## Parámetros actuales: limitación de tráfico y bloqueo de cuentas

**Dos defensas distintas, implementadas en `OrqelithAuth`:**

| Mecanismo | Configuración comprobada en código | Alcance |
| --- | --- | --- |
| Rate limiting `auth-public` | Ventana fija de **10 solicitudes en 1 minuto** por IP; cola **0**; exceso: **HTTP 429** | Solo acciones decoradas con `[EnableRateLimiting("auth-public")]`, incluidas rutas de Auth y controladores MFA/correo que usan la política. No es un límite global de las tres APIs. |
| Bloqueo de ASP.NET Core Identity | **5** fallos; cuenta bloqueada **15 minutos**; se habilita para usuarios nuevos | Por cuenta, no por IP. La contraseña incorrecta y el código MFA inválido se contabilizan en el flujo de `AuthService.LoginAsync`. |

Las acciones `login`, `register`, `refresh` y `contexto/{organizacionId}` llevan la política `auth-public`; `MfaController` y `EmailSecurityController` también usan esa política según sus atributos. Los valores son **configuración actual**, no límites medidos o dimensionados para producción. Un `401` de autenticación no debe tratarse como `429`, y el bloqueo de cuenta no significa bloqueo de toda la IP.

**Ajuste antes del despliegue público en producción (pendiente, no implementado):** revisar los umbrales con pruebas de carga y métricas de respuestas `429`, diferenciando rutas según sensibilidad, para **evitar falsos positivos**. Varios usuarios legítimos pueden compartir una dirección IP (oficinas, NAT, redes móviles). Configurar primero proxies inversos confiables y tratamiento correcto de IP de origen; nunca confiar ciegamente en un encabezado reenviado por el cliente. El objetivo es preservar la protección antiabuso sin impedir el acceso legítimo. Esta revisión no es requisito para que el código sea visible en GitHub: es previa a desplegarlo para uso público real.

**Contrato de experiencia para Angular:** manejar `429` con aviso de límite temporal y evitar reintentos automáticos agresivos; manejar la cuenta bloqueada con mensaje neutral y no prometer una cuenta regresiva exacta si la API no expone ese dato. Las pantallas no sustituyen la validación de servidor.

## Autorización y permisos verificables

Las políticas se definen en `OrqelithCommon/Security/Permissions.cs`; los controladores aplican `[Authorize(Policy = ...)]`. El JWT con contexto incluye `org_id`, `sid` y claims `orq_permission`. La política *fallback* requiere autenticación para endpoints nuevos salvo excepciones explícitas `[AllowAnonymous]`; Auth también comprueba que la sesión y los permisos del token sigan vigentes.

| Permiso | Finalidad y ejemplo real |
| --- | --- |
| `clientes.read` / `clientes.write` | Consultar/listar o crear/actualizar personas y empresas. |
| `cobros.read` / `cobros.write` | Consultar/listar o crear/actualizar cobros. |
| `pagos.read` / `pagos.write` | Consultar saldo/movimientos o registrar pagos/abonos. |
| `usuarios.manage` | Administrar usuarios o membresías autorizadas. |
| `organizaciones.manage` | Administración global de organizaciones. |
| `auditoria.read` | Consultar auditoría cuando la ruta lo permite. |

`AdministradorGlobal` dispone del conjunto global de permisos; `AdministradorEmpresa` del conjunto empresarial; `Operador` recibe únicamente permisos permitidos por `OperatorAllowlist` y su membresía. **No asumir que un operador tiene todos los permisos de la lista**. Las políticas también exigen MFA reciente a roles administrativos en acciones protegidas por permiso. El frontend puede ocultar opciones por permisos para mejorar UX, pero el backend decide toda autorización.

## Límites de seguridad que siguen pendientes

No hay que presentar la configuración local como garantía de seguridad productiva. Sigue pendiente evaluar despliegue HTTPS/TLS, orígenes CORS concretos, proxies confiables, gestión de secretos, controles y monitoreo de abuso, pruebas de carga, observabilidad y revisión independiente. El aislamiento por organización y la revocación de sesión SignalR tienen evidencia de pruebas específicas; no equivalen a una certificación general.
