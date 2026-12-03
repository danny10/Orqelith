-- Read-only report. Select the explicitly authorized database in SSMS before execution.
-- Cutoff is a planning threshold, NOT a retention policy or permission to delete.
SET NOCOUNT ON;
DECLARE @Database sysname = DB_NAME();
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();
DECLARE @ReviewCutoff datetimeoffset = DATEADD(day, -365, @Now);
IF @Database IN (N'OrqelithAuthDb', N'TramavirelAuthDb')
BEGIN
    EXEC sys.sp_executesql N'
        SELECT N''administrative audit'' AS Category, COUNT_BIG(*) AS ReviewCount
        FROM dbo.AuditoriaAuth WHERE CREADA_UTC < @Cutoff;
        SELECT N''expired refresh history'' AS Category, COUNT_BIG(*) AS ReviewCount
        FROM dbo.RefreshToken WHERE EXPIRA_UTC < @Cutoff;
    ', N'@Cutoff datetimeoffset', @ReviewCutoff;
    IF OBJECT_ID(N'dbo.PasswordRecoveryRequest', N'U') IS NOT NULL
        EXEC sys.sp_executesql N'SELECT N''expired recovery queue'' AS Category, COUNT_BIG(*) AS ReviewCount
            FROM dbo.PasswordRecoveryRequest WHERE ExpiresUtc <= @Now;', N'@Now datetimeoffset', @Now;
END
ELSE IF @Database IN (N'OrqelithClientesDb', N'TramavirelClientesDb', N'OrqelithCobrosDb', N'TramavirelCobrosDb')
BEGIN
    EXEC sys.sp_executesql N'SELECT N''business audit'' AS Category, COUNT_BIG(*) AS ReviewCount
        FROM dbo.AuditoriaOperaciones WHERE FECHA_UTC < @Cutoff;', N'@Cutoff datetimeoffset', @ReviewCutoff;
    IF @Database IN (N'OrqelithCobrosDb', N'TramavirelCobrosDb')
        EXEC sys.sp_executesql N'
            SELECT N''idempotency history (retain)'' AS Category, COUNT_BIG(*) AS ReviewCount
            FROM dbo.IdempotencyRecord WHERE FECHA_CREACION_UTC < @Cutoff;
            SELECT N''unpublished outbox (retain)'' AS Category, COUNT_BIG(*) AS ReviewCount
            FROM dbo.OutboxEvent WHERE PUBLICADO_UTC IS NULL;
            SELECT N''published outbox (retain for reconciliation)'' AS Category, COUNT_BIG(*) AS ReviewCount
            FROM dbo.OutboxEvent WHERE PUBLICADO_UTC IS NOT NULL AND OCURRIDO_UTC < @Cutoff;
        ', N'@Cutoff datetimeoffset', @ReviewCutoff;
END
ELSE THROW 50000, 'Select an authorized Auth, Clientes or Cobros database.', 1;
SELECT @Database AS DatabaseName, @ReviewCutoff AS ProposedReviewCutoff;
