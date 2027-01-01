-- SQL Server metadata only. Run against an approved restored database.
-- No user rows, definitions, credentials or schema changes are included.
SELECT s.name AS SchemaName, o.name AS ObjectName, o.type_desc AS ObjectType
FROM sys.objects AS o
JOIN sys.schemas AS s ON s.schema_id = o.schema_id
WHERE o.is_ms_shipped = 0 AND o.type IN ('U','V','P','FN','IF','TF','TR','SN')
ORDER BY s.name, o.name, o.type_desc;

SELECT s.name AS SchemaName, o.name AS ObjectName, c.column_id, c.name AS ColumnName,
       t.name AS SqlType, c.max_length, c.precision, c.scale, c.is_nullable, c.is_identity, c.is_computed
FROM sys.columns AS c
JOIN sys.objects AS o ON o.object_id = c.object_id
JOIN sys.schemas AS s ON s.schema_id = o.schema_id
JOIN sys.types AS t ON t.user_type_id = c.user_type_id
WHERE o.is_ms_shipped = 0 AND o.type IN ('U','V')
ORDER BY s.name, o.name, c.column_id;

SELECT s.name AS SchemaName, o.name AS ProcedureName, p.parameter_id, p.name AS ParameterName,
       t.name AS SqlType, p.max_length, p.precision, p.scale, p.is_output, p.is_readonly
FROM sys.parameters AS p
JOIN sys.objects AS o ON o.object_id = p.object_id
JOIN sys.schemas AS s ON s.schema_id = o.schema_id
JOIN sys.types AS t ON t.user_type_id = p.user_type_id
WHERE o.is_ms_shipped = 0 AND o.type = 'P'
ORDER BY s.name, o.name, p.parameter_id;

SELECT OBJECT_SCHEMA_NAME(i.object_id) AS SchemaName, OBJECT_NAME(i.object_id) AS TableName,
       i.name AS IndexName, i.is_primary_key, i.is_unique, ic.key_ordinal,
       COL_NAME(i.object_id, ic.column_id) AS ColumnName, ic.is_descending_key, ic.is_included_column
FROM sys.indexes AS i
JOIN sys.tables AS t ON t.object_id = i.object_id
JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
WHERE t.is_ms_shipped = 0 AND i.index_id > 0
ORDER BY SchemaName, TableName, IndexName, ic.index_column_id;

SELECT OBJECT_SCHEMA_NAME(k.parent_object_id) AS SchemaName, OBJECT_NAME(k.parent_object_id) AS TableName,
       COL_NAME(k.parent_object_id, k.parent_column_id) AS ColumnName,
       OBJECT_SCHEMA_NAME(k.referenced_object_id) AS TargetSchema,
       OBJECT_NAME(k.referenced_object_id) AS TargetTable,
       COL_NAME(k.referenced_object_id, k.referenced_column_id) AS TargetColumn,
       OBJECT_NAME(k.constraint_object_id) AS ConstraintName
FROM sys.foreign_key_columns AS k
ORDER BY SchemaName, TableName, ConstraintName, k.constraint_column_id;

SELECT OBJECT_SCHEMA_NAME(d.referencing_id) AS SchemaName, OBJECT_NAME(d.referencing_id) AS ObjectName,
       d.referenced_database_name, d.referenced_schema_name, d.referenced_entity_name
FROM sys.sql_expression_dependencies AS d
JOIN sys.objects AS o ON o.object_id = d.referencing_id
WHERE o.is_ms_shipped = 0
ORDER BY SchemaName, ObjectName, d.referenced_database_name, d.referenced_schema_name, d.referenced_entity_name;
