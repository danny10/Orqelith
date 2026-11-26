# SQL Server: índices y pruebas aisladas

[English](DATABASE-VALIDATION.md) · [Índice](INDEX.es.md)

## ¿Hay índices?
Sí. EF Core e Identity configuran índices de identidad y refresh tokens. `Persona` incorpora `IX_Persona_ORG_DOCUMENTO` único `(ORGANIZACION_ID, TIPO_DOCUMENTO, NUMERO_DOCUMENTO)`. `Pago` e `IdempotencyRecord` incorporan índices únicos por `(ORGANIZACION_ID, USUARIO_ID, CLAVE...)`; el historial de pagos usa `(COBRO_ID, FECHA_CREACION_UTC)`. `Cobro` cuenta con índices individuales para `PERSONA_ID` y `USUARIO_ID`. `Membresia` tiene índice por `USUARIO_ID` y clave primaria `(ORGANIZACION_ID, USUARIO_ID)`.

Estos índices son **una base válida**, no garantía de rendimiento: la base de datos elige los planes según volumen, estadísticas, distribución y parámetros. No se añaden índices arbitrarios por apariencia profesional.

## Verificar índices reales en SSMS
Ejecutar `scripts/DIAGNOSTICAR_INDICES_SQL.sql` contra una copia local de prueba; es **solo lectura**. Para consultas lentas, capturar planes de ejecución reales y evaluar índices compuestos que comiencen por `ORGANIZACION_ID` según filtros y ordenaciones. Prestar atención a `AuditoriaOperaciones`, listados `Persona`, `Cobro` y `Pago`.

## Pruebas SQL ya implementadas
Por seguridad las pruebas SQL están desactivadas hasta pasar `-Run`. Requieren SQL Server local con Windows Authentication y permisos `CREATE DATABASE`/`DROP DATABASE`. Generan nombres aleatorios de bases de prueba, no utilizan ni deben eliminar las bases `Orqelith*Db`.

```powershell
dotnet restore Orqelith.sln
powershell -ExecutionPolicy Bypass -File .\scripts\EJECUTAR_PRUEBAS_SQL_AISLADAS.ps1 -Run
```

Para validar la **historia de migraciones** (distinta de `EnsureCreated`):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\VALIDAR_MIGRACIONES_SQL_AISLADAS.ps1 -Run
```

Este segundo script genera tres nuevas bases con sufijo aleatorio, aplica migraciones EF y las deja disponibles para inspección. **No las borra automáticamente**. Identifica y elimina únicamente las bases temporales generadas después de revisar el resultado; nunca bases de trabajo.

## Cobertura adicional sugerida
- Comparar el esquema generado por `EnsureCreated` frente a las migraciones y medir índices reales.
- Escenarios concurrentes (abono simultáneo, misma idempotency key en dos solicitudes).
- Aislamiento en UPDATE y DELETE, SQL de auditoría, transacciones con fallos simulados.
- Medir rendimiento usando datos sintéticos, `SET STATISTICS IO/TIME` y planes reales, antes de nuevas migraciones de índices.

**Nota:** Estos comandos se entregan para ejecución en Windows. No se informa ningún resultado SQL que no haya sido ejecutado allí.
