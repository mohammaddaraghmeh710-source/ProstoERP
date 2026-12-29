-- Run in the existing ERP database before deploying the updated guide editor.
-- This script checks metadata only. It does not read or change stored guide content.
SET NOCOUNT ON;

DECLARE @Columns TABLE (TableName sysname, ColumnName sysname);
INSERT @Columns VALUES
    (N'SystemGuideSections', N'DetailsAr'),
    (N'SystemGuideSections', N'DetailsEn'),
    (N'SystemGuides', N'DetailsAr'),
    (N'SystemGuides', N'DetailsEn');

DECLARE @Parameters TABLE (ProcedureName sysname, ParameterName sysname);
INSERT @Parameters VALUES
    (N'SystemGuide_CreateSection', N'@DetailsAr'),
    (N'SystemGuide_CreateSection', N'@DetailsEn'),
    (N'SystemGuide_UpdateSection', N'@DetailsAr'),
    (N'SystemGuide_UpdateSection', N'@DetailsEn');

DECLARE @Checks TABLE (
    ObjectName sysname,
    MemberName sysname,
    SqlType sysname NULL,
    MaxLength smallint NULL
);

INSERT @Checks
SELECT e.TableName, e.ColumnName, TYPE_NAME(c.system_type_id), c.max_length
FROM @Columns AS e
LEFT JOIN sys.columns AS c ON c.object_id = OBJECT_ID(N'dbo.' + e.TableName, N'U')
                           AND c.name = e.ColumnName;

INSERT @Checks
SELECT e.ProcedureName, e.ParameterName, TYPE_NAME(p.system_type_id), p.max_length
FROM @Parameters AS e
LEFT JOIN sys.parameters AS p ON p.object_id = OBJECT_ID(N'dbo.' + e.ProcedureName, N'P')
                              AND p.name = e.ParameterName;

SELECT ObjectName, MemberName, SqlType, MaxLength,
       CASE WHEN SqlType = N'nvarchar' AND MaxLength = -1 THEN N'OK'
            WHEN SqlType IS NULL THEN N'Missing or metadata not visible'
            ELSE N'Expected nvarchar(max)' END AS Result
FROM @Checks
ORDER BY ObjectName, MemberName;

IF EXISTS (SELECT 1 FROM @Checks WHERE SqlType IS NULL OR SqlType <> N'nvarchar' OR MaxLength <> -1)
BEGIN
    RAISERROR(N'The selected database differs from the expected guide schema. Review the results above.', 16, 1);
    RETURN;
END;

SELECT DB_NAME() AS DatabaseName, N'Guide content schema verified. No migration required.' AS Result;
