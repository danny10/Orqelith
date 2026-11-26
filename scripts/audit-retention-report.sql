-- Read-only candidate report; execute only against OrqelithAuthDb.
IF DB_NAME() <> N'OrqelithAuthDb' THROW 50000, 'Select OrqelithAuthDb first.', 1;
DECLARE @Cutoff datetimeoffset = DATEADD(day, -365, SYSDATETIMEOFFSET());
SELECT @Cutoff AS ProposedCutoff, COUNT_BIG(*) AS Candidates
FROM dbo.AuditoriaAuth WHERE CREADA_UTC < @Cutoff;
