# Respaldos, actualización y recuperación

Antes de actualizar una instalación existente: detener escrituras, identificar instancia y bases SQL, respaldar código y configuración privada (Development, User Secrets y claves MFA fuera del repositorio), y hacer respaldo SQL de las tres bases. No copiar JWT ni secretos en Git. Mantener permisos restringidos y cifrado/retención conforme al entorno. Identifica las bases efectivas: las instalaciones nuevas usan `TramavirelAuthDb`, `TramavirelClientesDb` y `TramavirelCobrosDb`; las históricas pueden usar `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb`. No renombres bases existentes. En SSMS, por cada base confirmada: Tasks > Back Up, Full, Copy-only, destino nuevo privado accesible a la cuenta del servicio SQL; habilitar checksum. Confirmar éxito y verificar cada archivo con `RESTORE VERIFYONLY ... WITH CHECKSUM` desde SSMS seleccionando la ruta real. VERIFYONLY no es una restauración probada.

Para restauración de prueba: instancia aislada, nombres nuevos de bases, Files/Relocate all files a rutas distintas, no usar overwrite de bases originales. Revisar espacio, permisos y destino antes de ejecutar. Verificar historial EF, conteos, login/MFA con configuración correspondiente, coherencia de datos y pruebas funcionales. No copiar claves privadas a máquinas ajenas. Si falla un upgrade con escrituras, evaluar restauración coordinada de las tres bases y código compatible; no usar Down si destruye datos. Aislar tráfico durante recuperación. Mantener evidencia sin datos personales. La restauración debe comprobarse mediante una prueba aislada.

Actualización: `git pull --ff-only` únicamente en clon limpio, revisar cambios y respaldos, aplicar solo migraciones pendientes según migración controlada, con autorización expresa y verificar health/readiness. Un cambio documental no requiere migración ni reinstalación. No correr bootstrap, regenerar JWT o MFA en una instalación existente. No restaurar directamente sobre producción sin procedimiento aprobado y ventana de mantenimiento.

## Actualización controlada de una instalación existente

Esta guía se aplica únicamente a instalaciones existentes de TRAMAVIREL. Una instalación nueva debe seguir [SETUP](SETUP.es.md). No ejecutar el instalador de instalación nueva, recrear bases, regenerar JWT o MFA ni repetir el bootstrap sobre instalaciones existentes.

### Preparación y autorización

1. Identificar el commit instalado y la revisión objetivo; revisar cambios de esquema y compatibilidad de los tres servicios. Una actualización documental no requiere migraciones.
2. Detener las aplicaciones y escrituras. Comprobar la instancia SQL y las tres bases efectivas: los nombres nuevos son `TramavirelAuthDb`, `TramavirelClientesDb` y `TramavirelCobrosDb`; las instalaciones históricas pueden conservar los nombres `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb`. No renombrar bases existentes ni confiar en el nombre sin verificar el destino.
3. Respaldar código, configuración privada, key ring MFA y las tres bases siguiendo respaldo y recuperación. Verificar los respaldos y preparar una reversión coordinada.
4. Revisar el historial EF de cada base y las migraciones disponibles del servicio correspondiente. Confirmar autorización expresa para las bases y las migraciones pendientes antes de cualquier escritura. No generar migraciones nuevas para resolver un fallo de instalación.

### Aplicación controlada

5. Desde la raíz del repositorio, restaurar herramientas/dependencias y compilar la revisión compatible. Para cada servicio verificar el destino efectivo, incluidas las variables de proceso `TRAMAVIREL_AUTH_DB_CONNECTION_STRING`, `TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING` y `TRAMAVIREL_COBROS_DB_CONNECTION_STRING`, la configuración privada y la fábrica de diseño. Utilizar `dotnet ef database update` únicamente con el proyecto, contexto y conexión aprobados: Auth → Clientes → Cobros. No utilizar destinos implícitos ni guardar conexiones con credenciales en Git. La [guía de desarrollo](DEVELOPMENT.es.md) y los README de migraciones de cada servicio describen sus herramientas.
6. Confirmar historial EF y ausencia de migraciones pendientes. Arrancar los servicios con sus configuraciones originales; comprobar `/health` y `/health/ready`, inicio de sesión, MFA, permisos, aislamiento y operaciones relevantes. No crear otro Administrador Global si ya existe uno.
7. Ante errores, detener la transición y revisar el primer fallo; no aplicar Down destructivo ni repetir escrituras a ciegas. Una restauración requiere código compatible, bases coordinadas y claves correspondientes.

### Datos históricos y pruebas

Los registros comerciales históricos sin `ORGANIZACION_ID` quedan fuera del acceso ordinario. Conciliar uno a uno con documentación del propietario y sus cobros/pagos, sin asignar en masa por suposición. Cualquier ajuste de datos exige autorización y respaldo. Ejecutar las pruebas SQL de integración únicamente sobre bases aisladas y desechables mediante los procedimientos de [pruebas](TESTING.es.md), nunca sobre bases funcionales existentes. Las respuestas 401, 403 y 404 deben interpretarse según autenticación, contexto y aislamiento, no eliminar los controles para conseguir respuestas exitosas.

### Criterios de recuperación

Respaldar los dos almacenes Data Protection de Auth (Identity y MFA/cola de recuperación), no solo la base. Para Docker, conservar también el volumen `orqelith_auth_keys` y verificar permisos antes de restaurar. DPAPI depende de la cuenta/máquina de Windows; no asumir que copiar XML permite recuperación en otro PC. Con certificados, preservar de forma segura la clave privada y los certificados anteriores. RPO/RTO son objetivos que requieren acuerdo antes de producción; medirlos en un ensayo de restauración aislado. No hay objetivos garantizados ni CD habilitado.

Para exportar SQL idempotente revisable sin ejecutar migraciones, usar `scripts/EXPORTAR_MIGRACIONES_SQL.ps1`. Los tres archivos y sus hashes quedan en Descargas; su aplicación no está autorizada por la exportación.
