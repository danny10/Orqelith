# Diagnóstico de problemas frecuentes

> **Actualización vigente:** [Administración de organizaciones](ORGANIZACIONES_ADMIN.es.md). Esta especificación prevalece sobre flujos históricos de registro público, MFA temporal, contratos Postman y acceso global sin contexto.

[English](TROUBLESHOOTING.md) · [Índice](INDEX.es.md)

| Síntoma | Qué comprobar |
|---|---|
| No aparece `/swagger` | Confirma entorno `Development` y puertos `5101/5102/5103`. |
| Error de conexión SQL | Verifica que SQL Server esté iniciado, nombre de instancia local, Windows Auth y permisos. No uses bases ajenas. |
| `Jwt:Key` no configurado | Ejecuta el setup fresco o crea una clave privada idéntica para Auth/Clientes/Cobros. |
| `401` con token presente en Postman | Puede estar vencido/revocado; haz login/contexto nuevamente. Tener variable no garantiza JWT válido. |
| `403` para administrador | Comprueba rol, permisos, `org_id` y MFA verificado en la sesión vigente (máximo absoluto 8 h). |
| `404` al acceder a persona de otra empresa | Puede ser resultado **esperado** por aislamiento tenant. |
| `409` en idempotencia/sobrepago | Puede ser una prueba negativa **aprobada**; revisa el Test Results. |
| Correo pendiente | Deshabilitado por defecto: usar activación administrativa sin invitación. |
| Método 09-07 recibe `404` | `sesionId` debe ser un GUID de sesión real del usuario autenticado. |
| Reset contraseña invalida token | Recuperación puede revocar sesiones; vuelve a iniciar sesión con credenciales actualizadas. |
| Instalar Docker consume recursos | Docker es opcional; SQL Server local + `dotnet run` no requieren WSL 2. |

Si usas un proyecto que ya tiene bases y configuraciones propias, no ejecutes scripts diseñados para **instancias nuevas** sin revisar los destinos.


Para `DataSource`, variables SQL y creación del Global, seguir la ruta manual de [SETUP](SETUP.es.md). Nunca ejecutar el asistente fresco sobre bases existentes.
