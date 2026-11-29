# Tramavirel Admin — decisiones arquitectónicas

- Angular 22 standalone, lazy routes, `OnPush`, Signals para estado de sesión.
- Backend existente sin modificaciones: Auth 5101, Clientes 5102, Cobros 5103.
- Todas las llamadas locales usan proxy; no se agregan secretos ni configuraciones SQL.
- Tokens en memoria: recargar la página exige login nuevamente.
- La selección de organización requiere token contextual expedido por Auth.
- Los guards del cliente son UX; el backend aplica la autorización real.
- Material + CDK con licencia MIT; las dependencias transitivas deben auditarse una vez instaladas.
- Los clientes OpenAPI quedan pendientes de generarse desde Swagger ejecutado en el entorno local; los contratos de la Fase 1 se tiparon desde DTOs revisados.
- No hay conexión directa a SQL ni operaciones de inventario/facturación inexistentes.
