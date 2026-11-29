# Resiliencia y evolución de despliegue — Tramavirel

[English](RESILIENCE.md) · [Decisiones de arquitectura](DECISIONES-ARQUITECTURA.es.md)

## Comportamiento implementado actualmente

1. Si **Clientes** no responde al crear un cobro, `ClientesApiClient` agota su timeout de 10 segundos o captura un error HTTP y devuelve un error de dependencia. No se guarda el cobro: la validación de propietario/cliente ocurre antes del `SaveChanges`.
2. Si **Auth** no responde durante la validación de sesión de Clientes o Cobros, el request protegido es rechazado (*fail closed*) en un máximo configurado de 5 segundos por consulta a Auth. `GET /health` es una prueba de proceso, **no** de dependencias disponibles.
3. Si **SQL Server** no responde, las operaciones dependientes fallan; las transacciones de pagos/abonos protegen el estado frente a confirmaciones parciales. No hay orquestación de reintentos distribuidos ni broker.
4. El registro de cobros y pagos exige `Idempotency-Key` UUID para evitar duplicados cuando el cliente reintenta **con la misma clave y contenido**.

## Qué se espera implementar cuando Tramavirel se aloje en un servidor

- **Infraestructura:** conexiones cifradas TLS, configuración de certificados, secretos administrados, respaldos automáticos y restauración comprobada, SQL gestionado o redundante según SLA.
- **Observabilidad:** métricas de latencia/errores, logs estructurados centralizados, trazas distribuidas y alertas. Separar readiness (SQL/Auth/Clientes) de liveness (proceso activo).
- **Resiliencia HTTP:** timeouts por dependencia, circuit breakers, backoff con jitter y *bulkheads*. Reintentar automáticamente solo llamadas seguras/idempotentes; nunca duplicar pagos por retries indiscriminados.
- **Escalabilidad:** Auth de alta disponibilidad por depender de validación online en cada operación; analizar revocación distribuida y cachés con semántica de seguridad explícita antes de optimizar latencia.
- **Integridad eventual:** para eventos externos futuros, usar patrón outbox/inbox e idempotencia antes de incorporar mensajería. No introducir transacciones distribuidas como requisito del MVP.
- **Seguridad:** membresías por organización, auditoría, rotación de secretos, controles de proxy, mínimos privilegios para cada base, y pruebas de autorización multiusuario.

## Por qué NO se ha agregado todo mientras se desarrolla en SQL local

No existen cargas, SLA, infraestructura administrada ni tráfico suficientes para justificar broker, múltiples réplicas, un gateway productivo o circuit breakers complejos. Hacerlo ahora agregaría costes de mantenimiento, modos de fallo y dificultad de depuración sin evidencias de beneficio. Se implementan desde ya las invariantes importantes: autenticación, propiedad, transacciones, idempotencia y fallos cerrados. **La ubicación local no garantiza seguridad por sí sola**; antes de exponer el sistema a internet deben cumplirse los controles productivos.
