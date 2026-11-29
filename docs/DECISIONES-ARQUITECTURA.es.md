# Arquitectura de Tramavirel: microservicios frente a monolito modular

Tramavirel divide identidades (`OrqelithAuth`), clientes (`OrqelithClientes`) y obligaciones financieras (`OrqelithCobros`) porque representan contextos funcionales con reglas y modelos distintos. Los datos se almacenan en tres bases SQL Server independientes y una librería `OrqelithCommon` conserva contratos mínimos. La separación permite evolucionar las responsabilidades y comprobar su integración por HTTP. Los servicios están en una sola solución para simplificar el desarrollo local.

**No se sostiene que microservicios sean automáticamente superiores.** Desde el inicio requieren autenticación coherente, redes, observabilidad, migraciones coordinadas, manejo de caídas y operación independiente. Un monolito modular sería más económico para un MVP pequeño, y se reconsiderará si la operación distribuida no genera valor medible. Tramavirel elige por ahora los límites de dominio como un experimento arquitectónico documentado, no por demanda demostrada de escalado.

### Fallos entre servicios

- **Auth no responde:** Clientes y Cobros niegan nuevas peticiones autenticadas (fail closed). Es deliberado: admitir tokens sin saber si fueron revocados permitiría recuperar privilegios caducados. El tiempo máximo de consulta está acotado y se devuelve un error de dependencia, no se salta autorización.
- **Clientes no responde:** Cobros no puede validar un cliente nuevo y no crea un cobro sin esa validación. Las consultas a cobros existentes operan sobre su propia base.
- **SQL no responde:** la operación falla; nunca se confirma un cobro o un abono sin transacción. Reintentos de pagos deben utilizar clave de idempotencia y verificar estado antes de repetir.

### Desarrollo local vs producción

En desarrollo local se prioriza capacidad de diagnóstico, pruebas aisladas y no correr infraestructura distribuida costosa o innecesaria. En un despliegue real deben diseñarse métricas, logs centralizados, trazas, circuit breakers, retries SOLO en operaciones idempotentes, readiness/liveness, backups, restore drills, gestión de secretos, TLS entre APIs, MFA de administradores y protección perimetral. No son características de infraestructura desplegadas hoy.
