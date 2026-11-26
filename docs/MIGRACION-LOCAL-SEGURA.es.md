# Migración controlada — equipo local Orqelith

**Precaución:** esta actualización afecta el MODELO DE DATOS de tres bases Orqelith. El instalador de código no aplica migraciones ni toca credenciales o conexiones SSMS. Antes de migrar, realizar backup comprobable de `OrqelithAuthDb`, `OrqelithClientesDb` y `OrqelithCobrosDb`. Nunca utilizar bases de datos ajenas a Orqelith. Las migraciones se aplican manualmente y solo a los destinos confirmados.

1. Detener APIs locales para evitar peticiones durante la transición. Abrir el paquete y ejecutar `./01_VERIFICAR.ps1`; después `./02_APLICAR.ps1`. Estos comandos cambian únicamente código y documentación, respaldando archivos.
2. Verificar manualmente los tres backups SQL y confirmar que cada base seleccionada corresponde a Orqelith, con la instancia local esperada.
3. Aplicar las migraciones EF en orden Auth → Clientes → Cobros con `dotnet ef database update` **indicando explícitamente** una cadena local para cada servicio, mediante `AUTH_DB_CONNECTION_STRING`, `CLIENTES_DB_CONNECTION_STRING` o `COBROS_DB_CONNECTION_STRING`. No utilizar las conexiones por defecto de las fábricas sin comprobar el destino. `03_MIGRAR_ORQELITH.ps1` realiza controles de destino y pide autorización para cada base.
4. Migraciones anteriores incluidas: `SesionesYBloqueoDeCuenta` (Auth), `AislarPropiedadDeClientes` (Clientes). Nuevas: `OrganizacionesRolesYContextos` (Auth), `OrganizacionClientes` (Clientes), `OrganizacionCobros` y `AuditoriaOperaciones` (Clientes/Cobros).
5. Crear el primer administrador global desde consola mediante `04_CREAR_ADMIN_GLOBAL.ps1`, con un correo nuevo y contraseña privada. No hay endpoint público de bootstrap.
6. Login con ese administrador, usar `POST /api/auth/mfa/setup` pasando su contraseña, registrar la clave TOTP en autenticador, `POST /api/auth/mfa/enable` con código y volver a iniciar sesión indicando `codigoMfa`.
7. Crear organización y asignar usuarios previamente registrados y verificados. Los usuarios anteriores no reciben membresía automáticamente. Tras el cambio de rol, volver a iniciar sesión.
8. Los registros legados en Clientes y Cobros quedan con `ORGANIZACION_ID = NULL`. Conciliarlos uno a uno con documentación del propietario y sus cobros/pagos, sin hacerlo masivamente por suposición. Aplicar cambios SQL solo tras verificación y respaldo, y mantener IDs de organización coherentes en las tres bases.
9. Ejecutar pruebas SQL de aislamiento en una **base de pruebas desechable**, nunca sobre Orqelith productivo/local existente.

**Comportamiento esperado durante la transición:** los endpoints de negocio devuelven `401` o `403` a tokens sin membresía/permisos. Esto es protección deliberada. Las 35 llamadas anteriores de Postman no se ejecutan con los antiguos usuarios hasta crear organización, membresías, verificar correo y obtener JWT de nuevo contexto. Conserva una copia de la colección original.
