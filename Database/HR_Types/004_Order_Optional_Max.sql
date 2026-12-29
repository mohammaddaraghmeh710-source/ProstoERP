-- Caller owns transaction. Add nullable limits and deterministic display order.
SET XACT_ABORT ON;
IF COL_LENGTH('dbo.HR_Vacations_Types','Sort_Order') IS NULL
BEGIN
 ALTER TABLE dbo.HR_Vacations_Types ADD Sort_Order int NOT NULL CONSTRAINT DF_HR_Vacations_Types_Sort_Order DEFAULT(0);
 EXEC('UPDATE dbo.HR_Vacations_Types SET Sort_Order=ID');
END;
IF COL_LENGTH('dbo.HR_Leaves_Types','Sort_Order') IS NULL
BEGIN
 ALTER TABLE dbo.HR_Leaves_Types ADD Sort_Order int NOT NULL CONSTRAINT DF_HR_Leaves_Types_Sort_Order DEFAULT(0);
 EXEC('UPDATE dbo.HR_Leaves_Types SET Sort_Order=ID');
END;
ALTER TABLE dbo.HR_Vacations_Types ALTER COLUMN Max_Value int NULL;
ALTER TABLE dbo.HR_Leaves_Types ALTER COLUMN Max_Value decimal(9,2) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.HR_Vacations_Types') AND name='CK_HR_Vacations_Types_Sort_Order') EXEC(N'ALTER TABLE dbo.HR_Vacations_Types ADD CONSTRAINT CK_HR_Vacations_Types_Sort_Order CHECK(Sort_Order>=0)');
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.HR_Leaves_Types') AND name='CK_HR_Leaves_Types_Sort_Order') EXEC(N'ALTER TABLE dbo.HR_Leaves_Types ADD CONSTRAINT CK_HR_Leaves_Types_Sort_Order CHECK(Sort_Order>=0)');
GO
CREATE OR ALTER PROCEDURE dbo.Insert_HR_Vacations_Types
    @Core_ID int,
    @Name_AR nvarchar(200),
    @Name_En nvarchar(200),
    @Max_Value int,
    @AddedUser int,
    @Is_Active bit = 1,
    @Sort_Order int = 0
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.HR_Vacations_Types (Core_ID, Name_AR, Name_En, Max_Value, AddedUser, Is_Active, Sort_Order)
    VALUES (@Core_ID, LTRIM(RTRIM(@Name_AR)), LTRIM(RTRIM(@Name_En)), @Max_Value, @AddedUser, @Is_Active, @Sort_Order);
    SELECT CONVERT(int, SCOPE_IDENTITY()) AS NewID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Vacations_Types_All
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Vacations_Types WHERE Is_Deleted = 0
    ORDER BY Sort_Order, ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Vacations_Types_ByID
    @ID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Vacations_Types WHERE ID = @ID AND Is_Deleted = 0;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Vacations_Types_Filter
    @Keyword nvarchar(200) = NULL,
    @Is_Active bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Keyword = NULLIF(LTRIM(RTRIM(@Keyword)), N'');
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Vacations_Types
    WHERE Is_Deleted = 0
      AND (@Is_Active IS NULL OR Is_Active = @Is_Active)
      AND (@Keyword IS NULL OR CHARINDEX(@Keyword, Name_AR) > 0 OR CHARINDEX(@Keyword, Name_En) > 0)
    ORDER BY Sort_Order, ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Vacations_Types_ForDDL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Vacations_Types WHERE Is_Deleted = 0 AND Is_Active = 1
    ORDER BY Sort_Order, ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Update_HR_Vacations_Types_ByID
    @ID int,
    @Core_ID int,
    @Name_AR nvarchar(200),
    @Name_En nvarchar(200),
    @Max_Value int,
    @Is_Active bit,
    @Modified_User int,
    @Sort_Order int = 0
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HR_Vacations_Types
    SET Core_ID = @Core_ID, Name_AR = LTRIM(RTRIM(@Name_AR)), Name_En = LTRIM(RTRIM(@Name_En)),
        Max_Value = @Max_Value, Is_Active = @Is_Active, Sort_Order = @Sort_Order,
        Modified_User = @Modified_User, Modified_Date = GETDATE()
    WHERE ID = @ID AND Is_Deleted = 0;
    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Update_HR_Vacations_Types_IsActive_ByID
    @ID int,
    @Is_Active bit,
    @Modified_User int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HR_Vacations_Types
    SET Is_Active = @Is_Active, Modified_User = @Modified_User, Modified_Date = GETDATE()
    WHERE ID = @ID AND Is_Deleted = 0;
    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Update_HR_Vacations_Types_IsDeleted_ByID
    @ID int,
    @Modified_User int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HR_Vacations_Types
    SET Is_Deleted = 1, Is_Active = 0, Modified_User = @Modified_User, Modified_Date = GETDATE()
    WHERE ID = @ID AND Is_Deleted = 0;
    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Insert_HR_Leaves_Types
    @Core_ID int,
    @Name_AR nvarchar(200),
    @Name_En nvarchar(200),
    @Max_Value decimal(9,2),
    @AddedUser int,
    @Is_Active bit = 1,
    @Sort_Order int = 0
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.HR_Leaves_Types (Core_ID, Name_AR, Name_En, Max_Value, AddedUser, Is_Active, Sort_Order)
    VALUES (@Core_ID, LTRIM(RTRIM(@Name_AR)), LTRIM(RTRIM(@Name_En)), @Max_Value, @AddedUser, @Is_Active, @Sort_Order);
    SELECT CONVERT(int, SCOPE_IDENTITY()) AS NewID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Leaves_Types_All
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Leaves_Types WHERE Is_Deleted = 0
    ORDER BY Sort_Order, ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Leaves_Types_ByID
    @ID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Leaves_Types WHERE ID = @ID AND Is_Deleted = 0;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Leaves_Types_Filter
    @Keyword nvarchar(200) = NULL,
    @Is_Active bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Keyword = NULLIF(LTRIM(RTRIM(@Keyword)), N'');
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Leaves_Types
    WHERE Is_Deleted = 0
      AND (@Is_Active IS NULL OR Is_Active = @Is_Active)
      AND (@Keyword IS NULL OR CHARINDEX(@Keyword, Name_AR) > 0 OR CHARINDEX(@Keyword, Name_En) > 0)
    ORDER BY Sort_Order, ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Select_HR_Leaves_Types_ForDDL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ID, Core_ID, Name_AR, Name_En, Max_Value, Is_Active, Is_Deleted, AddedUser, AddedDate, Modified_User, Modified_Date, Sort_Order
    FROM dbo.HR_Leaves_Types WHERE Is_Deleted = 0 AND Is_Active = 1
    ORDER BY Sort_Order, ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Update_HR_Leaves_Types_ByID
    @ID int,
    @Core_ID int,
    @Name_AR nvarchar(200),
    @Name_En nvarchar(200),
    @Max_Value decimal(9,2),
    @Is_Active bit,
    @Modified_User int,
    @Sort_Order int = 0
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HR_Leaves_Types
    SET Core_ID = @Core_ID, Name_AR = LTRIM(RTRIM(@Name_AR)), Name_En = LTRIM(RTRIM(@Name_En)),
        Max_Value = @Max_Value, Is_Active = @Is_Active, Sort_Order = @Sort_Order,
        Modified_User = @Modified_User, Modified_Date = GETDATE()
    WHERE ID = @ID AND Is_Deleted = 0;
    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Update_HR_Leaves_Types_IsActive_ByID
    @ID int,
    @Is_Active bit,
    @Modified_User int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HR_Leaves_Types
    SET Is_Active = @Is_Active, Modified_User = @Modified_User, Modified_Date = GETDATE()
    WHERE ID = @ID AND Is_Deleted = 0;
    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Update_HR_Leaves_Types_IsDeleted_ByID
    @ID int,
    @Modified_User int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.HR_Leaves_Types
    SET Is_Deleted = 1, Is_Active = 0, Modified_User = @Modified_User, Modified_Date = GETDATE()
    WHERE ID = @ID AND Is_Deleted = 0;
    SELECT @@ROWCOUNT AS AffectedRows;
END;
GO
