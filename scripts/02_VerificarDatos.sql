-- SSMS: ejecutar despues de registrar usuario, persona y cobro con Postman.
-- Este script es administrativo; cada API solo accede a su propia base de datos.
SELECT TOP (10) Id, UserName, Email, NombreCompleto, Activo
FROM OrqelithAuthDb.dbo.Usuario ORDER BY FechaCreacionUtc DESC;
SELECT TOP (10) Id, TipoPersona, NumeroDocumento, RazonSocial, Nombres, Apellidos
FROM OrqelithClientesDb.dbo.Persona ORDER BY FechaCreacionUtc DESC;
SELECT TOP (10) Id, PersonaId, UsuarioId, TipoCobro, ValorTotal, SaldoPendiente, Estado
FROM OrqelithCobrosDb.dbo.Cobro ORDER BY FechaCreacionUtc DESC;
