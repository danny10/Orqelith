# Orqelith — Aceptación técnica y seguridad de la versión local

[English](ACCEPTANCE-2026-11-25.md) · [Índice](INDEX.es.md)

**Corte:** 25 de noviembre de 2026 (Colombia). **Estado:** aceptación local aprobada dentro del alcance evaluado; no es una certificación de producción ni una ejecución de CI alojado. Este informe prevalece sobre cifras y pendientes históricos contradictorios. El código del entorno de validación es la fuente de verdad para contratos y configuración.

## 1. Arquitectura y alcance

Tres APIs .NET 10 / ASP.NET Core / EF Core 10, SQL Server 2022 y biblioteca compartida `OrqelithCommon`. Auth (5101) administra identidades, MFA, sesiones, organizaciones, membresías y auditoría; Clientes (5102), personas naturales y empresas cliente; Cobros (5103), cobros, abonos, pagos, saldos, movimientos e idempotencia. Cada API tiene su propia base. Angular 22.3, Angular Material, Signals y TypeScript conforman la interfaz de administración (4200). Se validó la fase administrativa; las interfaces comerciales completas, inventario, ventas, facturación y reportes siguen en el roadmap. Las organizaciones son tenants, no clientes jurídicos.

## 2. Evidencia final de ejecución

| Proyecto | Total | Aprobadas | Fallidas | Omitidas |
|---|---:|---:|---:|---:|
| OrqelithAuth.Tests | 108 | 108 | 0 | 0 |
| OrqelithClientes.Tests | 30 | 30 | 0 | 0 |
| OrqelithCobros.Tests | 35 | 35 | 0 | 0 |
| **Backend** | **173** | **173** | **0** | **0** |
| Angular / Vitest | 52 | 52 | 0 | 0 |
| **Total** | **225** | **225** | **0** | **0** |

El desarrollador ejecutó `VALIDAR_CAMBIOS.ps1` de la entrega del 25 de noviembre sobre la copia local de validación. El script habilita las pruebas SQL aisladas, verifica el snapshot Auth mediante `has-pending-model-changes`, compila la solución y ejecuta los tres proyectos xUnit, lint, build Angular y Vitest. La salida final fue `VALIDACION AUTOMATIZADA OK`; los tres TRX se consultaron posteriormente y confirmaron los conteos. Vitest 4.1.12: 16/16 archivos, 52/52 pruebas. El aviso experimental de localStorage de Node no produjo fallos. Auditorías de la ejecución anterior (201 pruebas), antes del ajuste refresh: `dotnet list Orqelith.sln package --vulnerable --include-transitive` sin paquetes vulnerables detectados en los siete proyectos y `npm.cmd audit` con 0 vulnerabilidades detectadas. No se garantiza ausencia de vulnerabilidades desconocidas.

Evidencia local: `TestResults/correcciones_25nov_20261125_215200_142/` (tres TRX); conservar en privado. No publicar capturas con información personal, credenciales ni resultados brutos sin saneamiento. No se verificó un commit Git ni un hash de todos los archivos del disco, por lo que estos resultados no se atribuyen a una rama publicada. El informe se basa en las capturas y resultados aportados por el desarrollador, no en una nueva ejecución independiente.

### Regresión de recuperación de sesión y traslado

El HTTP 499 observado tras la rotación SQL motivó la recuperación idempotente descrita en [seguridad](HARDENING.es.md) y [guía de recargas](../frontend/docs/REFRESH_RELOAD.md). La nueva ejecución agregó 19 pruebas Auth y 5 Vitest: 225/225. Se reportaron 9/9 comprobaciones manuales en validación (F5, Ctrl+R, contexto, pestañas, MFA, revocación y logout) y 5/5 en el original. Network mostró cuatro solicitudes interrumpidas y dos 200, con la sesión conservada. No demuestra que se ejecutara específicamente el evento `REFRESH_DELIVERY_RECOVERED`. Las rutas de proceso confirmaron las APIs de validación; no se recibió el resultado de la conexión efectiva de esa ronda. La comprobación SHA-256 del parche en el original debe completarse por separado. Sin migración EF ni dependencias nuevas para el ajuste refresh. La publicación y las auditorías sobre el commit final siguen pendientes.

La actualización de MFA en la base original quedó verificada: 2 registros protegidos y luego 2 verificados, 0 pendientes; login con el autenticador existente confirmado. Procedimiento en [seguridad](SECURITY-HARDENING.es.md).

## 3. Aceptación técnica por API y SQL

Colección dirigida `Orqelith - Aceptación técnica pendiente 25-11`: 113 solicitudes diseñadas. El seguimiento de la aceptación registra el cierre de la colección; se dispone de resultados detallados de 018–113 en el seguimiento, no de evidencia individual de 001–017 en esta revisión. No confundir los 113 casos manuales con las 225 pruebas automatizadas ni con la colección general del repositorio.

| Casos | Escenario |
|---|---|
| 001–028 | Preparación, controles positivos y fixtures de dos organizaciones |
| 029–058 | Administrador Empresa A: contexto, lectura propia, acceso ajeno denegado, restricciones de gestión |
| 059–085 | Sin JWT, Operador y Consulta: permisos y alcance de propietario |
| 086–099 | Global contextualizado: aislamiento en ambas direcciones, sin alteraciones en B |
| 100–113 | Lotes de cuentas y membresías, no-op, sesión conservada y auditoría |

Resultados: 401 sin autenticación, 403 para políticas denegadas, 404 para recursos fuera del alcance y 200/201/204 en los controles positivos previstos. Consulta accedió al listado de cobros (083), que por sí solo no demuestra devolución de registros cuando está vacío. En el escenario financiero B se mantuvo el saldo ficticio de 500000 y cero movimientos; el cobro propio del Operador de 1000 con abono de 100 quedó con saldo 900. Pruebas 103, 108 y 112: sesión del segundo operador vigente (204). Los fallos iniciales de preparación/MFA/confirmación de lote fueron resueltos antes de continuar.

| Operación | Procesados | Omitidos | Eventos SQL |
|---|---:|---:|---:|
| CTA-BAJA (105) | 1 | 0 | 1 |
| CTA-MIXTO (106) | 1 | 1 | 1 |
| CTA-NOOP (107) | 0 | 2 | 0 |
| MEM-BAJA (109) | 1 | 0 | 2 |
| MEM-MIXTO (110) | 1 | 1 | 2 |
| MEM-NOOP (111) | 0 | 2 | 0 |

`05_Auditoria_Validacion.sql`, ejecutado en `OrqelithAuthValidacion` sobre `dbo.AuditoriaAuth`: 6 eventos del operador afectado, 4 transacciones, `EventosNoEsperados=0` para los motivos no-op y denegado. Los eventos de membresía incluyen la suspensión/reactivación automática de cuenta cuando corresponde. Se cotejaron actor, organización, entidad, campos modificados, motivo, valores anterior/nuevo y correlación con la API de auditoría (113). No se afirma una prueba adicional de persistencia tras reinicio ni auditoría regulatoria.

## 4. Decisiones de seguridad vigentes

- JWT 15 minutos; inactividad 30 minutos; duración absoluta 8 horas. MFA cuando corresponde en el login, no por cambio de contexto durante la misma sesión válida. Cinco fallos de contraseña / bloqueo 15 minutos. No cambiar estas duraciones sin decisión explícita.
- Refresh rotativo con hash persistido, HttpOnly/SameSite Strict para navegador, Secure en producción HTTPS. Access JWT en memoria; sessionStorage/localStorage conservan identificadores de sesión y manejadores no secretos, no JWT ni refresh. El transporte JSON de refresh es exclusivo del cliente no navegador en Development. Validación de sesión y contexto por Auth; fallo temporal de dependencia devuelve 503, no revocación ficticia.
- AdministradorGlobal gestiona administración global; incluso él debe seleccionar organización para operaciones comerciales. AdministradorEmpresa gestiona únicamente operadores autorizados, no otros administradores ni estado global de cuentas. Operador tiene permisos explícitos; Consulta tiene lectura explícita (clientes.read, cobros.read, pagos.read cuando asignados), sin escritura ni administración. Cobros/Pagos aplica además el alcance de propietario para Operador/Consulta. No se concede `clientes.write` inexistente en el catálogo probado. La interfaz no sustituye las políticas de API.
- Lotes retornan HTTP 200 con `procesados` y `omitidos`; si el estado coincide, no se modifica, audita ni revoca la sesión por esa operación. Suspensión automática por ausencia de acceso y suspensión manual se distinguen. Auditoría administrativa global con actor, entidad y correlación. La auditoría de intentos de seguridad es distinta del historial de modificaciones.
- Rate limit configurable, por IP y proceso: Auth 600/min, Clientes/Cobros 300/min, login 10/min, refresh 60/min, contexto 30/min. Ajustar con medición real y proxy confiable; no relajar por errores de preparación.
- Protección MFA mediante Data Protection, recuperación/activación inicial 30 min, confirmación de correo 24 h, CSP y flujos CI/escaneo documentados en [Endurecimiento](SECURITY-HARDENING.es.md). Su existencia no demuestra verificación de cada control en infraestructura real.

## 5. Checklist obligatorio antes de producción

| Control | Pendiente de verificación/acción |
|---|---|
| Transporte y proxy | HTTPS real, certificados, HSTS, orígenes CORS explícitos, cabeceras reenviadas solo de proxies confiables, cookies Secure, CSRF/Origin/Fetch Metadata, no registrar credenciales. |
| CSP y navegador | Validar política realmente aplicada en HTTPS, navegación, diálogos y refresh; Report-Only no es enforcement. |
| Identidad y secretos | Secret manager, permisos mínimos, rotación de claves, persistencia y protección del key ring MFA; comprobar conversión de filas existentes mediante conteos, backup/restauración y reinicio. |
| Correo | Mantener deshabilitado hasta configurar proveedor; probar entrega real, expiración, confirmación, recuperación y no enumeración por diferencias de tiempo/errores SMTP; evaluar desacoplar envío. |
| Rate limit y resiliencia | Verificar 429, 503 y recuperación en entorno aislado, límites frente a NAT y múltiples réplicas; no cambiar política de sesión aprobada. |
| SQL y operaciones | Validar migraciones en copia limpia/actualización respaldada, mínimos privilegios, cifrado, backups con restauración probada, monitoreo y alertas. No confundir snapshot con aplicación de migraciones. |
| Publicación y CI | Inspección de diff/secretos/historial, Gitleaks, CodeQL según habilitación, CI del commit exacto, protección de rama, evidencia backend/frontend; no asumir ejecución remota aprobada. |
| Pruebas adicionales | Pruebas de carga, seguridad independientes, accesibilidad, monitoreo y criterios operativos según despliegue; WAF/RLS/SIEM y otras decisiones de infraestructura no se declaran implementadas. |

La aceptación funcional previa y las pruebas dirigidas completadas no se repiten por defecto; ejecutar regresiones enfocadas cuando cambie código o configuración. No se requiere nueva migración para este documento ni para el ajuste visual final del selector Estado (confirmado por el desarrollador, seguido de build y pruebas correctas). El proyecto original, GitHub y cualquier proyecto externo permanecen fuera de esta actualización documental.
