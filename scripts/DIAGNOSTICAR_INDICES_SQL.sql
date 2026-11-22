-- Orqelith SQL Server: read-only index inventory, run in SSMS on a LOCAL test instance.
-- Does not create, drop or modify indexes, tables or data.
SET NOCOUNT ON;
USE OrqelithAuthDb;
SELECT DB_NAME() AS BASE_DATOS, OBJECT_SCHEMA_NAME(i.object_id) AS ESQUEMA,
       OBJECT_NAME(i.object_id) AS TABLA, i.name AS INDICE, i.type_desc AS TIPO,
       i.is_unique AS ES_UNICO, i.filter_definition AS FILTRO,
       STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(c.name)), ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS COLUMNAS_CLAVE
FROM sys.indexes i
JOIN sys.index_columns ic ON i.object_id=ic.object_id AND i.index_id=ic.index_id
JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
WHERE OBJECTPROPERTY(i.object_id, 'IsUserTable')=1 AND ic.key_ordinal>0
GROUP BY i.object_id, i.name, i.type_desc, i.is_unique, i.filter_definition
ORDER BY TABLA, INDICE;
USE OrqelithClientesDb;
SELECT DB_NAME() AS BASE_DATOS, OBJECT_SCHEMA_NAME(i.object_id) AS ESQUEMA,
       OBJECT_NAME(i.object_id) AS TABLA, i.name AS INDICE, i.type_desc AS TIPO,
       i.is_unique AS ES_UNICO, i.filter_definition AS FILTRO,
       STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(c.name)), ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS COLUMNAS_CLAVE
FROM sys.indexes i
JOIN sys.index_columns ic ON i.object_id=ic.object_id AND i.index_id=ic.index_id
JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
WHERE OBJECTPROPERTY(i.object_id, 'IsUserTable')=1 AND ic.key_ordinal>0
GROUP BY i.object_id, i.name, i.type_desc, i.is_unique, i.filter_definition
ORDER BY TABLA, INDICE;
USE OrqelithCobrosDb;
SELECT DB_NAME() AS BASE_DATOS, OBJECT_SCHEMA_NAME(i.object_id) AS ESQUEMA,
       OBJECT_NAME(i.object_id) AS TABLA, i.name AS INDICE, i.type_desc AS TIPO,
       i.is_unique AS ES_UNICO, i.filter_definition AS FILTRO,
       STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(c.name)), ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS COLUMNAS_CLAVE
FROM sys.indexes i
JOIN sys.index_columns ic ON i.object_id=ic.object_id AND i.index_id=ic.index_id
JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
WHERE OBJECTPROPERTY(i.object_id, 'IsUserTable')=1 AND ic.key_ordinal>0
GROUP BY i.object_id, i.name, i.type_desc, i.is_unique, i.filter_definition
ORDER BY TABLA, INDICE;
