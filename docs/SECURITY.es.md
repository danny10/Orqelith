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
