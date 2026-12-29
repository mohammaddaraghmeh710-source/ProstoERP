CREATE OR ALTER PROCEDURE [dbo].[Select_Brands_All]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ID,
        Logo,
        Title_Ar,
        Title_En,
        AddedUser,
        AddedDate,
        ModifyUser,
        ModifyDate,
        IsDeleted,
        IsActive
    FROM [dbo].[Brands]
    WHERE IsDeleted = 0
    ORDER BY ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[Select_Brands_ByID]
(
    @ID INT
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ID,
        Logo,
        Title_Ar,
        Title_En,
        AddedUser,
        AddedDate,
        ModifyUser,
        ModifyDate,
        IsDeleted,
        IsActive
    FROM [dbo].[Brands]
    WHERE ID = @ID;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[Select_JobTitle_Items_All]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        jti.ID,
        jti.JobTitle_ID,
        jti.Title_Ar,
        jti.Title_En,
        jti.Tool_Number,
        jti.Supplier_Account_ID,
        jti.MaintenanceCompanyID,
        jti.ItemTypeID,
        jti.AddedUser,
        jti.AddedDate,
        jti.ModifyUser,
        jti.ModifyDate,
        jti.IsDeleted,
        jti.IsActive,
        jt.ID       AS JobTitleID,
        jt.Title_Ar AS JobTitle_Title_Ar,
        jt.Title_En AS JobTitle_Title_En,
        d.ID        AS DepartmentID,
        d.Title_Ar  AS Department_Title_Ar,
        d.Title_En  AS Department_Title_En,
        b.ID        AS BranchID,
        b.Title_Ar  AS Branch_Title_Ar,
        b.Title_En  AS Branch_Title_En,
        br.ID       AS BrandID,
        br.Title_Ar AS Brand_Title_Ar,
        br.Title_En AS Brand_Title_En,
        s.Name_AR  AS Supplier_Title_Ar,
        s.Name_EN  AS Supplier_Title_En,
        mc.Name_AR AS Maintenance_Title_Ar,
        mc.Name_EN AS Maintenance_Title_En,
        it.Title_Ar AS ItemType_Title_Ar,
        it.Title_En AS ItemType_Title_En
    FROM dbo.JobTitle_Items jti
    LEFT JOIN dbo.JobTitles jt
        ON jt.ID = jti.JobTitle_ID
        AND ISNULL(jt.IsDeleted, 0) = 0
    LEFT JOIN dbo.Departments d
        ON d.ID = jt.DepartmentID
        AND ISNULL(d.IsDeleted, 0) = 0
    LEFT JOIN dbo.Branches b
        ON b.ID = d.BranchID
        AND ISNULL(b.IsDeleted, 0) = 0
    LEFT JOIN dbo.Brands br
        ON br.ID = b.BrandID
        AND ISNULL(br.IsDeleted, 0) = 0
    LEFT JOIN dbo.CRM_Accounts s
        ON s.ID = jti.Supplier_Account_ID
        AND ISNULL(s.Is_Deleted, 0) = 0
    LEFT JOIN dbo.CRM_Accounts mc
        ON mc.ID = jti.MaintenanceCompanyID
        AND ISNULL(mc.Is_Deleted, 0) = 0
    LEFT JOIN dbo.JobTitle_Items_Types it
        ON it.ID = jti.ItemTypeID
        AND ISNULL(it.IsDeleted, 0) = 0
    WHERE ISNULL(jti.IsDeleted, 0) = 0
    ORDER BY jti.ID DESC;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[Select_JobTitle_Items_Filter]
(
    @JobTitle_ID INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        jti.ID,
        jti.JobTitle_ID,
        jti.Title_Ar,
        jti.Title_En,
        jti.Tool_Number,
        jti.Supplier_Account_ID,
        jti.MaintenanceCompanyID,
        jti.ItemTypeID,
        jti.AddedUser,
        jti.AddedDate,
        jti.ModifyUser,
        jti.ModifyDate,
        jti.IsDeleted,
        jti.IsActive,
        jt.Title_Ar AS JobTitle_Title_Ar,
        jt.Title_En AS JobTitle_Title_En,
        s.Name_AR  AS Supplier_Title_Ar,
        s.Name_EN  AS Supplier_Title_En,
        mc.Name_AR AS Maintenance_Title_Ar,
        mc.Name_EN AS Maintenance_Title_En,
        it.Title_Ar AS ItemType_Title_Ar,
        it.Title_En AS ItemType_Title_En
    FROM dbo.JobTitle_Items jti
    LEFT JOIN dbo.JobTitles jt ON jt.ID = jti.JobTitle_ID
    LEFT JOIN dbo.CRM_Accounts s ON s.ID = jti.Supplier_Account_ID
    LEFT JOIN dbo.CRM_Accounts mc ON mc.ID = jti.MaintenanceCompanyID
    LEFT JOIN dbo.JobTitle_Items_Types it ON it.ID = jti.ItemTypeID
    WHERE ISNULL(jti.IsDeleted,0) = 0
      AND (@JobTitle_ID IS NULL OR jti.JobTitle_ID = @JobTitle_ID)
    ORDER BY jti.ID DESC;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[Select_JobTitle_Items_Filter_V2]
(
    @Tool_Number            NVARCHAR(100) = NULL,
    @ItemTypeID             INT = NULL,
    @TitleKeyword           NVARCHAR(200) = NULL,  -- يبحث بالاسم عربي/إنجليزي
    @BrandID                INT = NULL,
    @BranchID               INT = NULL,
    @DepartmentID           INT = NULL,
    @JobTitle_ID            INT = NULL,
    @Supplier_Account_ID             INT = NULL,
    @MaintenanceCompanyID   INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        jti.ID,
        jti.JobTitle_ID,
        jti.Tool_Number,
        jti.Title_Ar,
        jti.Title_En,
        jti.ItemTypeID,
        jti.Supplier_Account_ID,
        jti.MaintenanceCompanyID,
        jti.AddedUser,
        jti.AddedDate,
        jti.ModifyUser,
        jti.ModifyDate,
        jti.IsDeleted,
        jti.IsActive,
        it.Title_Ar  AS ItemType_Title_Ar,
        it.Title_En  AS ItemType_Title_En,
        s.Name_AR   AS Supplier_Title_Ar,
        s.Name_EN   AS Supplier_Title_En,
        mc.Name_AR  AS Maintenance_Title_Ar,
        mc.Name_EN  AS Maintenance_Title_En,
        jt.Title_Ar  AS JobTitle_Title_Ar,
        jt.Title_En  AS JobTitle_Title_En,
        d.ID         AS DepartmentID,
        d.Title_Ar   AS Department_Title_Ar,
        d.Title_En   AS Department_Title_En,
        b.ID         AS BranchID,
        b.Title_Ar   AS Branch_Title_Ar,
        b.Title_En   AS Branch_Title_En,
        br.ID        AS BrandID,
        br.Title_Ar  AS Brand_Title_Ar,
        br.Title_En  AS Brand_Title_En
    FROM dbo.JobTitle_Items jti
    INNER JOIN dbo.JobTitles jt ON jt.ID = jti.JobTitle_ID
    INNER JOIN dbo.Departments d ON d.ID = jt.DepartmentID
    INNER JOIN dbo.Branches b ON b.ID = d.BranchID
    INNER JOIN dbo.Brands br ON br.ID = b.BrandID
    LEFT JOIN dbo.JobTitle_Items_Types it ON it.ID = jti.ItemTypeID
    LEFT JOIN dbo.CRM_Accounts s ON s.ID = jti.Supplier_Account_ID
    LEFT JOIN dbo.CRM_Accounts mc ON mc.ID = jti.MaintenanceCompanyID
    WHERE ISNULL(jti.IsDeleted, 0) = 0
      AND (@Tool_Number IS NULL OR jti.Tool_Number LIKE '%' + @Tool_Number + '%')
      AND (@ItemTypeID IS NULL OR jti.ItemTypeID = @ItemTypeID)
      AND (
            @TitleKeyword IS NULL
            OR jti.Title_Ar LIKE '%' + @TitleKeyword + '%'
            OR jti.Title_En LIKE '%' + @TitleKeyword + '%'
          )
      AND (@BrandID IS NULL OR br.ID = @BrandID)
      AND (@BranchID IS NULL OR b.ID = @BranchID)
      AND (@DepartmentID IS NULL OR d.ID = @DepartmentID)
      AND (@JobTitle_ID IS NULL OR jt.ID = @JobTitle_ID)
      AND (@Supplier_Account_ID IS NULL OR jti.Supplier_Account_ID = @Supplier_Account_ID)
      AND (@MaintenanceCompanyID IS NULL OR jti.MaintenanceCompanyID = @MaintenanceCompanyID)
    ORDER BY jti.ID DESC;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[Update_Branches_ByID]
    @ID         INT,
    @BrandID    INT,
    @Title_Ar   NVARCHAR(MAX),
    @Title_En   NVARCHAR(MAX),
    @ModifyUser INT,
    @ModifyDate DATETIME,
    @IsActive   BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[Branches]
    SET
        [BrandID]   = @BrandID,
        [Title_Ar]  = @Title_Ar,
        [Title_En]  = @Title_En,
        [ModifyUser]= @ModifyUser,
        [ModifyDate]= @ModifyDate,
        [IsActive]  = @IsActive
WHERE ID = @ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[Update_Brands_ByID]
(
    @ID         INT,
    @Logo       NVARCHAR(MAX) = NULL,
    @Title_Ar   NVARCHAR(MAX),
    @Title_En   NVARCHAR(MAX),
    @ModifyUser INT = NULL,
    @IsActive   BIT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[Brands]
    SET
        Logo       = @Logo,
        Title_Ar   = @Title_Ar,
        Title_En   = @Title_En,
        ModifyUser = @ModifyUser,
        ModifyDate = GETDATE(),
        IsActive   = ISNULL(@IsActive, IsActive)
WHERE ID = @ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[Update_Departments_ByID]
    @ID         INT,
    @BranchID   INT,
    @Title_Ar   NVARCHAR(MAX),
    @Title_En   NVARCHAR(MAX),
    @ModifyUser INT,
    @ModifyDate DATETIME,
    @IsActive   BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[Departments]
    SET
        [BranchID]  = @BranchID,
        [Title_Ar]  = @Title_Ar,
        [Title_En]  = @Title_En,
        [ModifyUser]= @ModifyUser,
        [ModifyDate]= @ModifyDate,
        [IsActive]  = @IsActive
WHERE ID = @ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[Insert_Branches]
    @BrandID    INT,
    @Title_Ar   NVARCHAR(MAX),
    @Title_En   NVARCHAR(MAX),
    @AddedUser  INT,
    @AddedDate  DATETIME,
    @ModifyUser INT,
    @ModifyDate DATETIME,
    @IsDeleted  BIT,
    @IsActive   BIT,
    @ID         INT OUTPUT
AS
SET NOCOUNT ON;

INSERT INTO [dbo].[Branches] (
    [BrandID],
    [Title_Ar],
    [Title_En],
    [AddedUser],
    [AddedDate],
    [ModifyUser],
    [ModifyDate],
    [IsDeleted],
    [IsActive]
) VALUES (
    @BrandID,
    @Title_Ar,
    @Title_En,
    @AddedUser,
    @AddedDate,
    @ModifyUser,
    @ModifyDate,
    @IsDeleted,
    @IsActive
);

SET @ID = SCOPE_IDENTITY();
GO

CREATE OR ALTER PROCEDURE [dbo].[Insert_Brands]
(
    @Logo      NVARCHAR(MAX) = NULL,
    @Title_Ar  NVARCHAR(MAX),
    @Title_En  NVARCHAR(MAX),
    @AddedUser INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [dbo].[Brands]
    (
        Logo,
        Title_Ar,
        Title_En,
        AddedUser,
        AddedDate,
        IsDeleted,
        IsActive
    )
    VALUES
    (
        @Logo,
        @Title_Ar,
        @Title_En,
        @AddedUser,
        GETDATE(),
        0,      -- IsDeleted
        1       -- IsActive
    );

    SELECT SCOPE_IDENTITY() AS NewID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[Insert_Departments]
    @BranchID   INT,
    @Title_Ar   NVARCHAR(MAX),
    @Title_En   NVARCHAR(MAX),
    @AddedUser  INT,
    @AddedDate  DATETIME,
    @ModifyUser INT,
    @ModifyDate DATETIME,
    @IsDeleted  BIT,
    @IsActive   BIT,
    @ID         INT OUTPUT
AS
SET NOCOUNT ON;

INSERT INTO [dbo].[Departments] (
    [BranchID],
    [Title_Ar],
    [Title_En],
    [AddedUser],
    [AddedDate],
    [ModifyUser],
    [ModifyDate],
    [IsDeleted],
    [IsActive]
) VALUES (
    @BranchID,
    @Title_Ar,
    @Title_En,
    @AddedUser,
    @AddedDate,
    @ModifyUser,
    @ModifyDate,
    @IsDeleted,
    @IsActive
);

SET @ID = SCOPE_IDENTITY();
GO

CREATE OR ALTER PROCEDURE [dbo].[Update_JobTitle_Items_ByID]
(
    @ID                         INT,
    @JobTitle_ID                INT,
    @Title_Ar                   NVARCHAR(MAX),
    @Title_En                   NVARCHAR(MAX),
    @Tool_Number                NVARCHAR(100) = NULL,
    @Supplier_Account_ID                 INT = NULL,
    @MaintenanceCompanyID       INT = NULL,
    @ItemTypeID                 INT = NULL,
    @ModifyUser                 INT = NULL,
    @IsActive                   BIT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY BEGIN TRANSACTION;
    DECLARE @SupplierLock int;
    EXEC @SupplierLock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
    IF @SupplierLock<0 THROW 51201,N'السجل مشغول. أعد المحاولة.',1;
    EXEC dbo.CRM_Require_Tool_Supplier @ModifyUser,@Supplier_Account_ID,@JobTitle_ID,@ID;
    EXEC dbo.CRM_Require_Tool_Maintenance @ModifyUser,@MaintenanceCompanyID,@JobTitle_ID,@ID;
    DECLARE @Before xml=NULL,@After xml,@SavedID int;
    SELECT @Before=(SELECT ID,JobTitle_ID,Title_Ar,Title_En,Tool_Number,Supplier_Account_ID,MaintenanceCompanyID,IsActive AS Is_Active,IsDeleted AS Is_Deleted FROM dbo.JobTitle_Items WHERE ID=@ID FOR XML PATH('row'),TYPE);
    IF @Before IS NULL THROW 51201,N'الأداة غير موجودة.',1;

    UPDATE [dbo].[JobTitle_Items]
    SET JobTitle_ID                = @JobTitle_ID,
        Title_Ar                   = @Title_Ar,
        Title_En                   = @Title_En,
        Tool_Number                = @Tool_Number,
        Supplier_Account_ID                 = @Supplier_Account_ID,
        MaintenanceCompanyID       = @MaintenanceCompanyID,
        ItemTypeID                 = @ItemTypeID,
        ModifyUser                 = @ModifyUser,
        ModifyDate                 = GETDATE(),
        IsActive                   = ISNULL(@IsActive, IsActive)
    WHERE ID = @ID;
SELECT @After=(SELECT ID,JobTitle_ID,Title_Ar,Title_En,Tool_Number,Supplier_Account_ID,MaintenanceCompanyID,IsActive AS Is_Active,IsDeleted AS Is_Deleted FROM dbo.JobTitle_Items WHERE ID=@ID FOR XML PATH('row'),TYPE);
    INSERT dbo.CRM_Activity_Logs(Actor_ID,Account_ID,Entity,Record_ID,Action,Before_Data,After_Data) VALUES(@ModifyUser,NULL,N'JobTitle_Items',@ID,N'تعديل أداة',@Before,@After);
    COMMIT;
    
    END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[Insert_JobTitle_Items]
(
    @JobTitle_ID                INT,
    @Title_Ar                   NVARCHAR(MAX),
    @Title_En                   NVARCHAR(MAX),
    @Tool_Number                NVARCHAR(100) = NULL,
    @Supplier_Account_ID                 INT = NULL,
    @MaintenanceCompanyID       INT = NULL,
    @ItemTypeID                 INT = NULL,
    @AddedUser                  INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY BEGIN TRANSACTION;
    DECLARE @SupplierLock int;
    EXEC @SupplierLock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
    IF @SupplierLock<0 THROW 51201,N'السجل مشغول. أعد المحاولة.',1;
    EXEC dbo.CRM_Require_Tool_Supplier @AddedUser,@Supplier_Account_ID,@JobTitle_ID,NULL;
    EXEC dbo.CRM_Require_Tool_Maintenance @AddedUser,@MaintenanceCompanyID,@JobTitle_ID,NULL;
    DECLARE @Before xml=NULL,@After xml,@SavedID int;

    INSERT INTO [dbo].[JobTitle_Items]
    (
        JobTitle_ID,
        Title_Ar,
        Title_En,
        Tool_Number,
        Supplier_Account_ID,
        MaintenanceCompanyID,
        ItemTypeID,
        AddedUser,
        AddedDate,
        IsDeleted,
        IsActive
    )
    VALUES
    (
        @JobTitle_ID,
        @Title_Ar,
        @Title_En,
        @Tool_Number,
        @Supplier_Account_ID,
        @MaintenanceCompanyID,
        @ItemTypeID,
        @AddedUser,
        GETDATE(),
        0,
        1
    );
    SET @SavedID=CONVERT(int,SCOPE_IDENTITY());
SELECT @After=(SELECT ID,JobTitle_ID,Title_Ar,Title_En,Tool_Number,Supplier_Account_ID,MaintenanceCompanyID,IsActive AS Is_Active,IsDeleted AS Is_Deleted FROM dbo.JobTitle_Items WHERE ID=@SavedID FOR XML PATH('row'),TYPE);
    INSERT dbo.CRM_Activity_Logs(Actor_ID,Account_ID,Entity,Record_ID,Action,Before_Data,After_Data) VALUES(@AddedUser,NULL,N'JobTitle_Items',@SavedID,N'إضافة أداة',@Before,@After);
    COMMIT;
    SELECT CONVERT(decimal(38,0),@SavedID) AS NewID;
    END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[Insert_JobTitles]
    @DepartmentID INT,
    @Title_Ar     NVARCHAR(MAX),
    @Title_En     NVARCHAR(MAX),
    @AddedUser    INT,
    @AddedDate    DATETIME,
    @ModifyUser   INT,
    @ModifyDate   DATETIME,
    @IsDeleted    BIT,
    @IsActive     BIT,
    @ID           INT OUTPUT
AS
SET NOCOUNT ON;

INSERT INTO [dbo].[JobTitles] (
    [DepartmentID],
    [Title_Ar],
    [Title_En],
    [AddedUser],
    [AddedDate],
    [ModifyUser],
    [ModifyDate],
    [IsDeleted],
    [IsActive]
) VALUES (
    @DepartmentID,
    @Title_Ar,
    @Title_En,
    @AddedUser,
    @AddedDate,
    @ModifyUser,
    @ModifyDate,
    @IsDeleted,
    @IsActive
);

SET @ID = SCOPE_IDENTITY();
GO
CREATE OR ALTER PROCEDURE [dbo].[Update_JobTitles_ByID]
    @ID           INT,
    @DepartmentID INT,
    @Title_Ar     NVARCHAR(MAX),
    @Title_En     NVARCHAR(MAX),
    @ModifyUser   INT,
    @ModifyDate   DATETIME,
    @IsActive     BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[JobTitles]
    SET
        [DepartmentID] = @DepartmentID,
        [Title_Ar]     = @Title_Ar,
        [Title_En]     = @Title_En,
        [ModifyUser]   = @ModifyUser,
        [ModifyDate]   = @ModifyDate,
        [IsActive]     = @IsActive
WHERE ID = @ID;
END
GO
DECLARE @Tables table(Name sysname);INSERT @Tables VALUES('Brands'),('Branches'),('Departments'),('JobTitles'),('JobTitle_Items');
DECLARE @Fields table(Name sysname);INSERT @Fields VALUES('Policies_Ar'),('Policies_En'),('Working_Method_Video_Ar'),('Working_Method_Video_En'),('Evaluation_Method_Video_Ar'),('Evaluation_Method_Video_En');
DECLARE @SQL nvarchar(max)=N'';
SELECT @SQL=@SQL+N'ALTER TABLE dbo.'+QUOTENAME(t.Name)+N' DROP CONSTRAINT '+QUOTENAME(ch.name)+N';' FROM @Tables t JOIN sys.check_constraints ch ON ch.parent_object_id=OBJECT_ID('dbo.'+t.Name) WHERE EXISTS(SELECT 1 FROM @Fields f WHERE CHARINDEX(f.Name,ch.definition)>0);
SELECT @SQL=@SQL+N'ALTER TABLE dbo.'+QUOTENAME(t.Name)+N' DROP CONSTRAINT '+QUOTENAME(d.name)+N';' FROM @Tables t JOIN sys.columns c ON c.object_id=OBJECT_ID('dbo.'+t.Name) JOIN @Fields f ON f.Name=c.name JOIN sys.default_constraints d ON d.object_id=c.default_object_id;
EXEC sys.sp_executesql @SQL;SET @SQL=N'';
SELECT @SQL=@SQL+N'ALTER TABLE dbo.'+QUOTENAME(t.Name)+N' DROP COLUMN '+QUOTENAME(f.Name)+N';' FROM @Tables t CROSS JOIN @Fields f WHERE COL_LENGTH('dbo.'+t.Name,f.Name) IS NOT NULL;
EXEC sys.sp_executesql @SQL;
GO
UPDATE dbo.CRM_Activity_Logs SET Before_Data.modify('delete //*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]') WHERE Before_Data.exist('//*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]')=1;
GO
UPDATE dbo.CRM_Activity_Logs SET After_Data.modify('delete //*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]') WHERE After_Data.exist('//*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]')=1;
GO
UPDATE dbo.Customer_Portal_Activity SET Before_Data.modify('delete //*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]') WHERE Before_Data.exist('//*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]')=1;
GO
UPDATE dbo.Customer_Portal_Activity SET After_Data.modify('delete //*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]') WHERE After_Data.exist('//*[local-name()="Policies_Ar" or local-name()="Policies_En" or local-name()="Working_Method_Video_Ar" or local-name()="Working_Method_Video_En" or local-name()="Evaluation_Method_Video_Ar" or local-name()="Evaluation_Method_Video_En"]')=1;
GO
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'Prosto.PolicyExecutionRetired') EXEC sys.sp_addextendedproperty @name=N'Prosto.PolicyExecutionRetired',@value=1;
GO
