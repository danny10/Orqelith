> **Nota de transición (21-11-2026):** este documento describe controles de una etapa anterior. Para la arquitectura multiempresa propuesta consulte [SEGURIDAD-MULTIEMPRESA.es.md](SEGURIDAD-MULTIEMPRESA.es.md) y [MIGRACION-LOCAL-SEGURA.es.md](MIGRACION-LOCAL-SEGURA.es.md). No aplicar instrucciones anteriores que contradigan la migración multiempresa.

# Aislamiento de clientes, migraciones y datos anteriores

[English](ISOLATION.md) · [Seguridad](SECURITY.es.md)

## Regla de autorización actual

Cada `Persona` pertenece a **un usuario** (`PROPIETARIO_USUARIO_ID`), derivado exclusivamente del identificador del JWT validado. Una empresa es una persona jurídica con detalles `Empresa`, por lo que hereda su propiedad. Las API no aceptan un propietario suministrado por el cliente.

Los usuarios Operador y Consulta solo pueden consultar o editar los registros autorizados de su propietario. El rol global `Administrador` tiene acceso a los registros de cualquier propietario, incluso registros históricos sin propietario asignado; no cambia automáticamente la titularidad. Cobros, pagos y abonos usan la misma regla estricta, y Cobros solo puede referenciar un cliente visible para su JWT al crear el cobro. No es todavía multiempresa con membresías de equipos: se añadirá como una etapa separada.

## Importante: datos locales existentes

La migración de Clientes crea `PROPIETARIO_USUARIO_ID` **nullable** sin eliminar filas. Los datos antiguos quedan con `NULL` y quedan **ocultos a los usuarios no administradores** hasta que tú verifiques su propietario. No se asignarán automáticamente al primer usuario ni al administrador, porque eso podría exponer datos privados.

1. Antes de aplicar la migración, respaldar **solo las bases de Tramavirel** y comprobar el servidor de destino. No tocar conexiones de otros proyectos.
2. Aplicar manualmente `AislarPropiedadDeClientes` en `OrqelithClientesDb`, y `SesionesYBloqueoDeCuenta` en `OrqelithAuthDb`. No ejecutar migraciones de otras bases por accidente.
3. Identificar los registros legados con una consulta manual de solo lectura:

   ```sql
   SELECT PERSONA_ID, TIPO_DOCUMENTO, NUMERO_DOCUMENTO, RAZON_SOCIAL, EMAIL
   FROM dbo.Persona WHERE PROPIETARIO_USUARIO_ID IS NULL;
   ```

4. Para cada registro comprobar qué usuario real es el propietario (la tabla `Usuario` está en `OrqelithAuthDb`) y registrar la decisión. Después de confirmar IDs y que el documento no colisiona con otro registro del mismo propietario, hacer la asignación **individual y explícita**:

   ```sql
   -- Ejecutar exclusivamente en la base OrqelithClientesDb, tras verificar los GUID.
   UPDATE dbo.Persona
   SET PROPIETARIO_USUARIO_ID = 'GUID-VALIDADO-DEL-USUARIO'
   WHERE PERSONA_ID = 'GUID-VALIDADO-DE-PERSONA'
     AND PROPIETARIO_USUARIO_ID IS NULL;
   ```

5. No continuar hasta que los clientes y cobros antiguos que necesitas sean accesibles por su usuario correcto. `Cobro.PersonaId` no es FK física entre bases; revisar las relaciones existentes.

**Advertencia:** esta migración cambia el esquema de las bases y la autorización de lectura. No ejecutes el script sobre bases equivocadas, no copies credenciales de otros sistemas ni reasignes masivamente sin revisión. `dotnet ef database update` sigue siendo una operación manual y consciente.

## Sesiones anteriores

El cambio agrega `SESION_ID` nullable a RefreshToken. Los tokens anteriores se rechazarán al no tener sesión asociada y los usuarios deberán volver a iniciar sesión. No se borran los registros originales. Una cuenta bloqueada no puede iniciar sesión ni renovar tokens mientras dure el bloqueo.

## Permisos actuales del Administrador global

- `Administrador` es un rol **global del sistema**, no un administrador de empresa. Su acceso cruzado se deriva del rol firmado en el JWT y verificado por ASP.NET Core; el cliente no puede decidirlo con un parámetro.
- Puede leer y modificar personas, empresas y cobros de otros usuarios; puede registrar pagos/abonos en cobros ajenos, respetando todas las validaciones de estado, concurrencia, saldos e idempotencia.
- Las creaciones realizadas por un administrador quedan asociadas al administrador que las creó. La capacidad de crear registros expresamente a nombre de otro usuario y la gestión de usuarios/roles no se habilitan por este parche.
- `Operador` y `Consulta` conservan aislamiento: 404 para recursos ajenos (evita revelar su existencia).
- La paginación y filtros actuales no son un inventario exhaustivo para administradores: los listados siguen limitados a 100 resultados por consulta.
- Al introducir multiempresa se distinguirán `AdministradorPlataforma` y `AdministradorEmpresa` con pertenencia a organización. No se debe suponer que los permisos globales actuales son válidos para un SaaS multiempresa.
