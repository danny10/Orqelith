# Concurrencia comercial — Entrega 1, paquete 1 (E1-P1)

[English](CONCURRENCY-COMMERCIAL.md) · [API](API.es.md) · [Pruebas Postman](../postman/TESTING-GUIDE.es.md)

Candidato sobre la reconstrucción de `160a877`. No certifica compilación, migraciones aplicadas, pruebas ejecutadas ni integración Git. El alcance es Clientes (ORQ-AUD-002) y edición de Cobros. La revisión de Auth, operaciones administrativas y experiencia Angular compartida sigue pendiente en E1; no se declara concurrencia integral cerrada.

## Contrato y decisiones

- Persona, Empresa y Cobro tienen `ROW_VERSION rowversion NOT NULL`, generado por SQL Server. No representa una fecha, orden de negocio ni permiso; se trata como token opaco. Los DTO de lectura/creación devuelven el valor en Base64 (ocho bytes decodificados). Los listados también devuelven versiones. Los PUT de personas y cobros requieren `rowVersion`; el PUT de empresas requiere además `empresaRowVersion`. Este último campo debe estar presente, aunque sea `null` si la fila complementaria no existía al consultar. Las creaciones no exigen versiones.
- Tras cargar el recurso con los filtros de organización, propietario y permisos ya existentes, el servicio compara la versión enviada con la leída. En Clientes, las entidades rastreadas conservan el valor original de concurrencia y EF lo incluye en UPDATE. `DbUpdateConcurrencyException` se convierte en 409. Empresa guarda Persona, Empresa y auditorías con un solo SaveChanges; los conflictos de inserción del detalle heredado también son 409. No se guarda parcialmente ninguna de las dos filas.
- En Cobros, `ExecuteUpdateAsync` conserva los predicados de organización, propietario y estado Pendiente, añade la igualdad de la versión y comprueba filas afectadas. La auditoría y la lectura de la versión resultante se realizan en la transacción antes de confirmar. Los pagos siguen usando saldo condicionado, idempotencia y Outbox; no se modifican sus escrituras ni se propaga cancelación a ellas. SQL Server cambia la versión del cobro cuando un pago cambia la fila.
- Petición inválida: 400. Recurso no autorizado con petición válida: 404 (o 401/403 según la política). Conflicto: 409 ProblemDetails. Las notificaciones existentes se emiten únicamente después de una acción exitosa. No retornar el estado de recursos no autorizados ni reintentar automáticamente con una versión nueva.
- El cambio exige coordinar consumidores de los tres PUT. No hay formularios comerciales Angular implementados en la línea base; el futuro formulario conservará el token de la consulta original y el borrador si recibe 409. No mostrará versiones ni identificadores técnicos. Cobros sigue consumiendo el DTO reducido de lectura de Clientes. No se cambian rutas ni políticas.

## Esquema

| Servicio | Migración propuesta | Cadena esperada |
|---|---|---:|
| Auth | Sin cambios | 17 |
| Clientes | `20261128010000_ConcurrenciaClientes` | 7 |
| Cobros | `20261128010100_ConcurrenciaCobros` | 9 |

Total esperado: 33. Las columnas nuevas no requieren normalizar datos existentes. Las migraciones y sus modelos se han preparado estáticamente siguiendo los modelos previos; comprobar obligatoriamente `HasPendingModelChanges`, aplicación y reversión mediante el SDK y SQL Server real antes de integrar. No aplicar sobre el original antes de respaldo, validación y merge. Revertir solo con APIs detenidas y código compatible: Clientes a `20261122010000_IndicesListadosYAuditoria`, Cobros a `20261127140000_AmpliarNombreClienteCobro`. Reaplicar genera otros tokens: cerrar borradores abiertos. No revertir otras migraciones ni eliminar datos comerciales.

## Aceptación

- Ejecutar todas las pruebas xUnit sin SQL; ejecutar pruebas SQL aisladas reales con `scripts/EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1 -Run`. Las nuevas pruebas cubren versiones inválidas, obsoletas, conflicto de cada fila, rollback de auditoría, edición cruzada entre endpoints, detalle heredado, dos ediciones de cobro y pago que invalida la edición anterior; se comprueba reversión/reaplicación de las migraciones y datos conservados.
- Importar colección de 207 solicitudes (10 nuevas) y entorno vacío. Ejecutar grupos 03 y 04 tras sus precondiciones. Los nuevos casos 03.05a–c, 03.08a–d y 04.17a–c verifican 409, 400 y datos/versiones conservados; 18.04 sigue esperando 404. Ejecutar solo contra datos sintéticos aislados. No ejecutar Run all.
- Ejecutar las regresiones previas de Auth, Clientes, Cobros, Angular, formato, lint, compilación, auditoría de dependencias y Gitleaks. Ninguna prueba automatizada aislada sustituye las otras.
- Comparar los hashes de la línea base con el archivo exportado de Git y respaldar/sincronizar únicamente los archivos autorizados. No tocar originales hasta validación y PR. Sin cambios en workflows, JWT, MFA, CORS, Docker, índices ni dependencias. Los seis hallazgos cerrados y exclusiones anteriores se conservan.
