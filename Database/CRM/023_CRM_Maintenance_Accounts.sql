IF OBJECT_ID('dbo.Maintenance_Companies','U') IS NOT NULL
BEGIN
 DECLARE @Actor int=(SELECT TOP(1) ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY ID);
 IF @Actor IS NULL THROW 51201,N'يلزم وجود مدير نظام فعال للترحيل.',1;
 DECLARE @Type int=(SELECT ID FROM dbo.CRM_Account_Types WHERE System_Code='MAINTENANCE');
 IF @Type IS NULL BEGIN
  IF EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE Normalized_Name=UPPER(N'شركات الصيانة'))
   UPDATE dbo.CRM_Account_Types SET System_Code='MAINTENANCE' WHERE Normalized_Name=UPPER(N'شركات الصيانة') AND System_Code IS NULL AND Is_Deleted=0;
  ELSE INSERT dbo.CRM_Account_Types(Name_AR,Name_EN,System_Code,AddedUser) VALUES(N'شركات الصيانة','Maintenance companies','MAINTENANCE',@Actor);
  SELECT @Type=ID FROM dbo.CRM_Account_Types WHERE System_Code='MAINTENANCE';
 END;
 IF @Type IS NULL THROW 51201,N'راجع نوع شركات الصيانة قبل الترحيل.',1;
 IF EXISTS(SELECT 1 FROM dbo.Maintenance_Companies WHERE LEN(Title_Ar)>200 OR LEN(Title_En)>200) THROW 51201,N'اسم شركة صيانة أطول من حد العملاء.',1;
 IF EXISTS(SELECT 1 FROM dbo.JobTitle_Items i LEFT JOIN dbo.Maintenance_Companies c ON c.ID=i.MaintenanceCompanyID WHERE i.MaintenanceCompanyID IS NOT NULL AND c.ID IS NULL) THROW 51201,N'يوجد ارتباط صيانة قديم غير صالح.',1;
 DECLARE @Map table(Legacy_ID int PRIMARY KEY,Account_ID int NOT NULL);
 DECLARE @Old int,@Name nvarchar(200),@Account int,@Brand int,@Before xml,@After xml;
 DECLARE companies CURSOR LOCAL FAST_FORWARD FOR SELECT ID,COALESCE(NULLIF(LTRIM(RTRIM(Title_Ar)),N''),N'شركة صيانة قديمة #'+CONVERT(nvarchar(20),ID)) FROM dbo.Maintenance_Companies ORDER BY ID;
 OPEN companies;FETCH NEXT FROM companies INTO @Old,@Name;
 WHILE @@FETCH_STATUS=0 BEGIN
  SET @Account=NULL;SET @Brand=NULL;
  IF EXISTS(SELECT 1 FROM dbo.CRM_Accounts WHERE Normalized_Name=UPPER(LTRIM(RTRIM(@Name)))) THROW 51201,N'اسم شركة صيانة يطابق عميلًا موجودًا. راجع الهوية قبل الترحيل.',1;
  SELECT @Brand=MIN(b.BrandID) FROM dbo.JobTitle_Items i JOIN dbo.JobTitles j ON j.ID=i.JobTitle_ID JOIN dbo.Departments d ON d.ID=j.DepartmentID JOIN dbo.Branches b ON b.ID=d.BranchID WHERE i.MaintenanceCompanyID=@Old;
  INSERT dbo.CRM_Accounts(Name_AR,Name_EN,Account_Type_ID,Brand_ID,Is_Active,Is_Deleted,AddedUser,AddedDate,Modified_User,Modified_Date)
   SELECT @Name,c.Title_En,@Type,@Brand,ISNULL(c.IsActive,0),ISNULL(c.IsDeleted,0),CASE WHEN EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=c.AddedUser) THEN c.AddedUser ELSE @Actor END,ISNULL(c.AddedDate,GETDATE()),CASE WHEN EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=c.ModifyUser) THEN c.ModifyUser END,c.ModifyDate FROM dbo.Maintenance_Companies c WHERE c.ID=@Old;
  SET @Account=CONVERT(int,SCOPE_IDENTITY());INSERT @Map VALUES(@Old,@Account);
  INSERT dbo.CRM_Account_Brands(Account_ID,Brand_ID,AddedUser)
   SELECT DISTINCT @Account,b.BrandID,@Actor FROM dbo.JobTitle_Items i JOIN dbo.JobTitles j ON j.ID=i.JobTitle_ID JOIN dbo.Departments d ON d.ID=j.DepartmentID JOIN dbo.Branches b ON b.ID=d.BranchID WHERE i.MaintenanceCompanyID=@Old;
  SELECT @Before=(SELECT * FROM dbo.Maintenance_Companies WHERE ID=@Old FOR XML PATH('Legacy_Maintenance'),TYPE);
  SELECT @After=(SELECT ID,Name_AR,Name_EN,Account_Type_ID,Brand_ID FROM dbo.CRM_Accounts WHERE ID=@Account FOR XML PATH('row'),TYPE);
  INSERT dbo.CRM_Activity_Logs(Actor_ID,Account_ID,Entity,Record_ID,Action,Before_Data,After_Data) VALUES(@Actor,@Account,N'Accounts',@Account,N'ترحيل شركة صيانة',@Before,@After);
  FETCH NEXT FROM companies INTO @Old,@Name;
 END;CLOSE companies;DEALLOCATE companies;
 IF OBJECT_ID('dbo.FK_JobTitle_Items_Maintenance','F') IS NOT NULL ALTER TABLE dbo.JobTitle_Items DROP CONSTRAINT FK_JobTitle_Items_Maintenance;
 UPDATE i SET MaintenanceCompanyID=m.Account_ID FROM dbo.JobTitle_Items i JOIN @Map m ON m.Legacy_ID=i.MaintenanceCompanyID;
END;
IF OBJECT_ID('dbo.FK_JobTitle_Items_MaintenanceAccount','F') IS NULL ALTER TABLE dbo.JobTitle_Items WITH CHECK ADD CONSTRAINT FK_JobTitle_Items_MaintenanceAccount FOREIGN KEY(MaintenanceCompanyID) REFERENCES dbo.CRM_Accounts(ID);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.JobTitle_Items') AND name='IX_JobTitle_Items_MaintenanceAccount') CREATE INDEX IX_JobTitle_Items_MaintenanceAccount ON dbo.JobTitle_Items(MaintenanceCompanyID);

GO

CREATE OR ALTER PROCEDURE dbo.CRM_Maintenance_Options @Actor_ID int,@Include_Unavailable bit=0 AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor_ID AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51200,N'هذه الخدمة لمدير النظام فقط.',1;
 SELECT a.ID,a.Name_AR,a.Name_EN,CONVERT(bit,CASE WHEN a.Is_Active=1 AND a.Is_Deleted=0 AND t.Is_Active=1 AND t.Is_Deleted=0 THEN 1 ELSE 0 END) Is_Available,
 ISNULL((SELECT STRING_AGG(CONVERT(varchar(max),ab.Brand_ID),',') FROM dbo.CRM_Account_Brands ab WHERE ab.Account_ID=a.ID),'') Brand_IDs
 FROM dbo.CRM_Accounts a JOIN dbo.CRM_Account_Types t ON t.ID=a.Account_Type_ID WHERE t.System_Code='MAINTENANCE' AND (@Include_Unavailable=1 OR (a.Is_Active=1 AND a.Is_Deleted=0 AND t.Is_Active=1 AND t.Is_Deleted=0)) ORDER BY a.Name_AR,a.ID;
END;

GO

CREATE OR ALTER PROCEDURE dbo.CRM_Require_Tool_Maintenance @Actor_ID int,@Account_ID int,@JobTitle_ID int,@Current_Item_ID int=NULL AS
BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor_ID AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51200,N'هذه الخدمة لمدير النظام فقط.',1;
 DECLARE @Brand int=(SELECT b.BrandID FROM dbo.JobTitles j JOIN dbo.Departments d ON d.ID=j.DepartmentID JOIN dbo.Branches b ON b.ID=d.BranchID WHERE j.ID=@JobTitle_ID);
 IF @Account_ID IS NULL OR @Brand IS NULL THROW 51201,N'اختر عميل الصيانة والعلامة التجارية.',1;
 IF EXISTS(SELECT 1 FROM dbo.JobTitle_Items i JOIN dbo.JobTitles j ON j.ID=i.JobTitle_ID JOIN dbo.Departments d ON d.ID=j.DepartmentID JOIN dbo.Branches b ON b.ID=d.BranchID JOIN dbo.CRM_Account_Brands ab ON ab.Account_ID=i.MaintenanceCompanyID AND ab.Brand_ID=@Brand JOIN dbo.CRM_Accounts ma ON ma.ID=i.MaintenanceCompanyID JOIN dbo.CRM_Account_Types mt ON mt.ID=ma.Account_Type_ID AND mt.System_Code='MAINTENANCE' WHERE i.ID=@Current_Item_ID AND i.MaintenanceCompanyID=@Account_ID AND b.BrandID=@Brand) RETURN;
 IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Accounts a JOIN dbo.CRM_Account_Types t ON t.ID=a.Account_Type_ID JOIN dbo.CRM_Account_Brands ab ON ab.Account_ID=a.ID AND ab.Brand_ID=@Brand JOIN dbo.Brands b ON b.ID=ab.Brand_ID WHERE a.ID=@Account_ID AND t.System_Code='MAINTENANCE' AND a.Is_Active=1 AND a.Is_Deleted=0 AND t.Is_Active=1 AND t.Is_Deleted=0 AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0) THROW 51201,N'اختر عميلًا فعالًا من نوع شركات الصيانة ومرتبطًا بعلامة الأداة.',1;
END;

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

CREATE OR ALTER PROCEDURE [dbo].[Select_JobTitle_Items_ByID]
(
    @ID INT
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        jti.*,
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
    WHERE jti.ID = @ID
      AND ISNULL(jti.IsDeleted,0) = 0;
END

GO

CREATE OR ALTER PROCEDURE [dbo].[Select_JobTitle_Items_ByJobTitle_ID]
(
    @JobTitle_ID INT
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        jti.*,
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
    WHERE jti.JobTitle_ID = @JobTitle_ID
      AND ISNULL(jti.IsDeleted,0) = 0;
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

CREATE OR ALTER PROCEDURE [dbo].[Select_JobTitle_Items_FullDetails_ByID]
    @JobTitle_ItemsID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1)
        /* ========= JobTitle_Items ========= */
        JTI.[ID]                    AS [JobTitle_ItemsID],
        JTI.[JobTitle_ID]           AS [JobTitle_ID],
        JTI.[Title_Ar]              AS [Item_Title_Ar],
        JTI.[Title_En]              AS [Item_Title_En],
        JTI.[Tool_Number]           AS [Tool_Number],
        JTI.[Supplier_Account_ID]            AS [Supplier_Account_ID],
        JTI.[MaintenanceCompanyID]  AS [MaintenanceCompanyID],
        JTI.[ItemTypeID]            AS [ItemTypeID],
        /* ========= JobTitle ========= */
        ISNULL(JT.[DepartmentID], 0)        AS [DepartmentID],
        ISNULL(JT.[Title_Ar], N'')          AS [JobTitle_Title_Ar],
        ISNULL(JT.[Title_En], N'')          AS [JobTitle_Title_En],
        /* ========= Department ========= */
        ISNULL(D.[BranchID], 0)             AS [BranchID],
        ISNULL(D.[Title_Ar], N'')           AS [Department_Title_Ar],
        ISNULL(D.[Title_En], N'')           AS [Department_Title_En],
        /* ========= Branch ========= */
        ISNULL(B.[BrandID], 0)              AS [BrandID],
        ISNULL(B.[Title_Ar], N'')           AS [Branch_Title_Ar],
        ISNULL(B.[Title_En], N'')           AS [Branch_Title_En],
        /* ========= Brand ========= */
        ISNULL(BR.[Title_Ar], N'')          AS [Brand_Title_Ar],
        ISNULL(BR.[Title_En], N'')          AS [Brand_Title_En],
        ISNULL(BR.[Logo], N'')              AS [Brand_Logo],
        /* ========= Supplier ========= */
        ISNULL(s.[Name_AR], N'')           AS [Supplier_Title_Ar],
        ISNULL(s.[Name_EN], N'')           AS [Supplier_Title_En],
        /* ========= Maintenance Company ========= */
        ISNULL(mc.Name_AR, N'')          AS [MaintenanceCompany_Title_Ar],
        ISNULL(mc.Name_EN, N'')          AS [MaintenanceCompany_Title_En],
        /* ========= Item Type ========= */
        ISNULL(TY.[Title_Ar], N'')          AS [ItemType_Title_Ar],
        ISNULL(TY.[Title_En], N'')          AS [ItemType_Title_En],
        /* ========= Formatted Org Structure (Arabic/English) ========= */
        (ISNULL(BR.[Title_Ar], N'') + N' / ' +
         ISNULL(B.[Title_Ar],  N'') + N' / ' +
         ISNULL(D.[Title_Ar],  N'') + N' / ' +
         ISNULL(JT.[Title_Ar], N''))        AS [OrgStructure_Ar],
        (ISNULL(BR.[Title_En], N'') + N' / ' +
         ISNULL(B.[Title_En],  N'') + N' / ' +
         ISNULL(D.[Title_En],  N'') + N' / ' +
         ISNULL(JT.[Title_En], N''))        AS [OrgStructure_En]
    FROM [dbo].[JobTitle_Items] JTI
    LEFT JOIN [dbo].[JobTitles] JT
        ON JT.[ID] = JTI.[JobTitle_ID]
       AND ISNULL(JT.[IsDeleted], 0) = 0
    LEFT JOIN [dbo].[Departments] D
        ON D.[ID] = JT.[DepartmentID]
       AND ISNULL(D.[IsDeleted], 0) = 0
    LEFT JOIN [dbo].[Branches] B
        ON B.[ID] = D.[BranchID]
       AND ISNULL(B.[IsDeleted], 0) = 0
    LEFT JOIN [dbo].[Brands] BR
        ON BR.[ID] = B.[BrandID]
       AND ISNULL(BR.[IsDeleted], 0) = 0
    LEFT JOIN dbo.CRM_Accounts S
        ON S.[ID] = JTI.[Supplier_Account_ID]
       AND ISNULL(s.[Is_Deleted], 0) = 0
    LEFT JOIN dbo.CRM_Accounts MC
        ON MC.[ID] = JTI.[MaintenanceCompanyID]
       AND ISNULL(MC.[Is_Deleted], 0) = 0
    LEFT JOIN [dbo].[JobTitle_Items_Types] TY
        ON TY.[ID] = JTI.[ItemTypeID]
       AND ISNULL(TY.[IsDeleted], 0) = 0
    WHERE JTI.[ID] = @JobTitle_ItemsID
      AND ISNULL(JTI.[IsDeleted], 0) = 0;
END

GO

CREATE OR ALTER PROCEDURE [dbo].[Select_JobTitle_Items_Search]
(
    @BrandID             INT = NULL,
    @BranchID            INT = NULL,
    @DepartmentID        INT = NULL,
    @JobTitle_ID         INT = NULL,
    @Supplier_Account_ID          INT = NULL,
    @MaintenanceCompanyID INT = NULL,
    @ItemTypeID          INT = NULL,
    @Tool_Number         NVARCHAR(100) = NULL,
    @Tool_Name           NVARCHAR(200) = NULL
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
        jti.ItemTypeID,
        jti.Supplier_Account_ID,
        jti.MaintenanceCompanyID,
        jti.AddedDate,
        jti.IsDeleted,
        jti.IsActive,
        b.Title_Ar  AS Brand_Title_Ar,
        br.Title_Ar AS Branch_Title_Ar,
        d.Title_Ar  AS Department_Title_Ar,
        jt.Title_Ar AS JobTitle_Title_Ar,
        it.Title_Ar AS ItemType_Title_Ar,
        s.Name_AR  AS Supplier_Title_Ar,
        mc.Name_AR AS MaintenanceCompany_Title_Ar,
        (ISNULL(b.Title_Ar,'') + ' / ' + ISNULL(br.Title_Ar,'') + ' / ' + ISNULL(d.Title_Ar,'') + ' / ' + ISNULL(jt.Title_Ar,'')) AS OrgStructure_Ar
    FROM dbo.JobTitle_Items jti
    INNER JOIN dbo.JobTitles jt ON jt.ID = jti.JobTitle_ID
    INNER JOIN dbo.Departments d ON d.ID = jt.DepartmentID
    INNER JOIN dbo.Branches br ON br.ID = d.BranchID
    INNER JOIN dbo.Brands b ON b.ID = br.BrandID
    LEFT JOIN dbo.JobTitle_Items_Types it ON it.ID = jti.ItemTypeID
    LEFT JOIN dbo.CRM_Accounts s ON s.ID = jti.Supplier_Account_ID
    LEFT JOIN dbo.CRM_Accounts mc ON mc.ID = jti.MaintenanceCompanyID
    WHERE ISNULL(jti.IsDeleted,0) = 0
      AND (@BrandID IS NULL OR b.ID = @BrandID)
      AND (@BranchID IS NULL OR br.ID = @BranchID)
      AND (@DepartmentID IS NULL OR d.ID = @DepartmentID)
      AND (@JobTitle_ID IS NULL OR jti.JobTitle_ID = @JobTitle_ID)
      AND (@Supplier_Account_ID IS NULL OR jti.Supplier_Account_ID = @Supplier_Account_ID)
      AND (@MaintenanceCompanyID IS NULL OR jti.MaintenanceCompanyID = @MaintenanceCompanyID)
      AND (@ItemTypeID IS NULL OR jti.ItemTypeID = @ItemTypeID)
      AND (@Tool_Number IS NULL OR jti.Tool_Number LIKE '%' + @Tool_Number + '%')
      AND (
            @Tool_Name IS NULL
            OR jti.Title_Ar LIKE '%' + @Tool_Name + '%'
            OR jti.Title_En LIKE '%' + @Tool_Name + '%'
          )
    ORDER BY jti.ID DESC;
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

CREATE OR ALTER PROCEDURE dbo.CRM_Save_Accounts @Actor_ID int,@ID int=0,@Data xml,@Version binary(8)=NULL AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY BEGIN TRANSACTION;
 DECLARE @Name_AR nvarchar(200)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Name_AR/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Name_AR/text())[1]','nvarchar(max)'))),N''))>200 THROW 51201,N'اسم العميل: النص أطول من الحد المسموح.',1;
IF @Name_AR IS NULL THROW 51201,N'اسم العميل: هذا الحقل مطلوب.',1;
DECLARE @Name_EN nvarchar(200)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Name_EN/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Name_EN/text())[1]','nvarchar(max)'))),N''))>200 THROW 51201,N'الاسم الإنجليزي: النص أطول من الحد المسموح.',1;
DECLARE @Account_Type_ID int=TRY_CONVERT(int,NULLIF(LTRIM(RTRIM(@Data.value('(/row/Account_Type_ID/text())[1]','nvarchar(max)'))),N''));
IF NULLIF(LTRIM(RTRIM(@Data.value('(/row/Account_Type_ID/text())[1]','nvarchar(max)'))),N'') IS NOT NULL AND @Account_Type_ID IS NULL THROW 51201,N'نوع العميل: القيمة غير صحيحة.',1;
DECLARE @Brand_ID int=TRY_CONVERT(int,NULLIF(LTRIM(RTRIM(@Data.value('(/row/Brand_ID/text())[1]','nvarchar(max)'))),N''));
IF @Data.exist('/row/Brand_ID')=1 AND @Brand_ID IS NOT NULL AND @Brand_ID<=0 THROW 51201,N'العلامة التجارية غير صحيحة.',1;
DECLARE @BranchText nvarchar(max)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Branch_ID/text())[1]','nvarchar(max)'))),N'');
DECLARE @Branch_ID int=TRY_CONVERT(int,@BranchText);
IF @BranchText IS NOT NULL AND (@Branch_ID IS NULL OR @Branch_ID<=0) THROW 51201,N'الفرع: القيمة غير صحيحة.',1;
DECLARE @Owner_ID int=TRY_CONVERT(int,NULLIF(LTRIM(RTRIM(@Data.value('(/row/Owner_ID/text())[1]','nvarchar(max)'))),N''));
IF NULLIF(LTRIM(RTRIM(@Data.value('(/row/Owner_ID/text())[1]','nvarchar(max)'))),N'') IS NOT NULL AND @Owner_ID IS NULL THROW 51201,N'مسؤول العميل: القيمة غير صحيحة.',1;
DECLARE @Phone nvarchar(50)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Phone/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Phone/text())[1]','nvarchar(max)'))),N''))>50 THROW 51201,N'هاتف الشركة: النص أطول من الحد المسموح.',1;
DECLARE @Email nvarchar(254)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Email/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Email/text())[1]','nvarchar(max)'))),N''))>254 THROW 51201,N'بريد الشركة: النص أطول من الحد المسموح.',1;
DECLARE @Address nvarchar(500)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Address/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Address/text())[1]','nvarchar(max)'))),N''))>500 THROW 51201,N'العنوان: النص أطول من الحد المسموح.',1;
DECLARE @Country nvarchar(100)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Country/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Country/text())[1]','nvarchar(max)'))),N''))>100 THROW 51201,N'البلد: النص أطول من الحد المسموح.',1;
DECLARE @Website nvarchar(500)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Website/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Website/text())[1]','nvarchar(max)'))),N''))>500 THROW 51201,N'الموقع الإلكتروني: النص أطول من الحد المسموح.',1;
DECLARE @Registration_Number nvarchar(100)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Registration_Number/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Registration_Number/text())[1]','nvarchar(max)'))),N''))>100 THROW 51201,N'رقم تسجيل الشركة: النص أطول من الحد المسموح.',1;
DECLARE @Notes nvarchar(2000)=NULLIF(LTRIM(RTRIM(@Data.value('(/row/Notes/text())[1]','nvarchar(max)'))),N'');
IF LEN(NULLIF(LTRIM(RTRIM(@Data.value('(/row/Notes/text())[1]','nvarchar(max)'))),N''))>2000 THROW 51201,N'ملاحظات: النص أطول من الحد المسموح.',1;
DECLARE @lock int; EXEC @lock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
IF @lock<0 THROW 51201,N'السجل مشغول، أعد المحاولة.',1;
DECLARE @Admin bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor_ID AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THEN 1 ELSE 0 END;
IF @ID<0 THROW 51201,N'رقم السجل غير صحيح.',1;
 DECLARE @Active bit=TRY_CONVERT(bit,NULLIF(@Data.value('(/row/Is_Active/text())[1]','nvarchar(5)'),''));
 IF @Active IS NULL SET @Active=1;
 DECLARE @Scope int=NULL,@OldScope int=NULL,@Before xml=NULL,@After xml=NULL;
SET @Scope=@ID;
IF (@ID=0 AND @Admin=0 AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Accounts a JOIN dbo.UsersMembers u ON u.ID=a.Owner_ID WHERE a.Owner_ID=@Actor_ID AND a.Is_Deleted=0 AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0)) OR (@ID<>0 AND dbo.CRM_CanAccess(@Actor_ID,@ID)=0) THROW 51201,N'ليس لديك صلاحية لهذه العملية.',1;
IF @ID<>0 BEGIN
 SELECT @OldScope=ID FROM dbo.CRM_v_Accounts WHERE ID=@ID;
IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Accounts WHERE ID=@ID AND Is_Deleted=0 AND Row_Version=@Version) THROW 51201,N'تم تعديل السجل أو إلغاؤه. حدّث الصفحة قبل الحفظ.',1;
IF dbo.CRM_CanAccess(@Actor_ID,@OldScope)=0 THROW 51201,N'ليس لديك صلاحية للسجل السابق.',1;
SELECT @Before=(SELECT ID,Name_AR,Name_EN,Account_Type_ID,Brand_ID,Branch_ID,Owner_ID,Phone,Email,Address,Country,Website,Registration_Number,Notes,Normalized_Name,Is_Active,Is_Deleted,AddedUser,AddedDate,Modified_User,Modified_Date,Row_Version,(SELECT sb.Brand_ID,b.Title_Ar Name_AR,b.Title_En Name_EN FROM dbo.CRM_Account_Brands sb JOIN dbo.Brands b ON b.ID=sb.Brand_ID WHERE sb.Account_ID=@ID ORDER BY sb.Brand_ID FOR XML PATH('Brand'),ROOT('Account_Brands'),TYPE),(SELECT br.Branch_ID,br.Brand_ID,b.Title_Ar Name_AR,b.Title_En Name_EN,bb.Title_Ar BrandName FROM dbo.CRM_Account_Branches br JOIN dbo.Branches b ON b.ID=br.Branch_ID JOIN dbo.Brands bb ON bb.ID=br.Brand_ID WHERE br.Account_ID=@ID ORDER BY br.Brand_ID,br.Branch_ID FOR XML PATH('Branch'),ROOT('Account_Branches'),TYPE) FROM dbo.CRM_Accounts WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE); END;
IF @Account_Type_ID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE ID=@Account_Type_ID AND Is_Active=1 AND ISNULL(Is_Deleted,0)=0) AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Accounts WHERE ID=@ID AND Account_Type_ID=@Account_Type_ID) THROW 51201,N'نوع العميل: العنصر غير متاح أو غير فعال.',1;
DECLARE @Supplier bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE ID=@Account_Type_ID AND System_Code='SUPPLIER' AND Is_Deleted=0) THEN 1 ELSE 0 END;
DECLARE @OldType int=(SELECT Account_Type_ID FROM dbo.CRM_Accounts WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID);
DECLARE @WasSupplier bit=CASE WHEN EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE ID=@OldType AND System_Code='SUPPLIER') THEN 1 ELSE 0 END;
DECLARE @BrandData bit=CASE WHEN @Data.exist('/row/Account_Brands')=1 OR @Data.exist('/row/Supplier_Brands')=1 THEN 1 ELSE 0 END;
IF @Admin=0 AND (@Supplier<>@WasSupplier OR ((@Supplier=1 OR @WasSupplier=1) AND @BrandData=1)) THROW 51200,N'تغيير نوع المورد وعلاماته متاح لمدير النظام فقط.',1;
IF EXISTS(SELECT 1 FROM dbo.JobTitle_Items WHERE MaintenanceCompanyID=@ID) AND EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE ID=@OldType AND System_Code='MAINTENANCE') AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE ID=@Account_Type_ID AND System_Code='MAINTENANCE') THROW 51201,N'لا يمكن تغيير نوع عميل صيانة مرتبط بأدوات. عدّل ارتباط الأدوات أولًا.',1;
IF @WasSupplier=1 AND @Supplier=0 AND EXISTS(SELECT 1 FROM dbo.JobTitle_Items WHERE Supplier_Account_ID=@ID) THROW 51201,N'لا يمكن تغيير نوع مورد مرتبط بأدوات.',1;
DECLARE @Coverage table(ID int PRIMARY KEY);
IF @Data.exist('/row/Account_Brands')=1 BEGIN
 IF EXISTS(SELECT 1 FROM @Data.nodes('/row/Account_Brands/Brand') x(n) WHERE TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)')) IS NULL OR TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)'))<=0) THROW 51201,N'العلامة التجارية غير صحيحة.',1;
 INSERT @Coverage SELECT DISTINCT TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)')) FROM @Data.nodes('/row/Account_Brands/Brand') x(n);
END ELSE BEGIN
 IF @Brand_ID IS NOT NULL INSERT @Coverage VALUES(@Brand_ID);
 IF @Data.exist('/row/Supplier_Brands')=1 BEGIN
  IF @Supplier=0 THROW 51201,N'علامات المورد غير صالحة لهذا النوع.',1;
  IF EXISTS(SELECT 1 FROM @Data.nodes('/row/Supplier_Brands/Brand') x(n) WHERE TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)')) IS NULL OR TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)'))<=0) THROW 51201,N'علامة المورد غير صحيحة.',1;
  INSERT @Coverage SELECT DISTINCT TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)')) FROM @Data.nodes('/row/Supplier_Brands/Brand') x(n) WHERE NOT EXISTS(SELECT 1 FROM @Coverage c WHERE c.ID=TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)')));
 END ELSE IF @Data.exist('/row/Brand_ID')=0 INSERT @Coverage SELECT Brand_ID FROM dbo.CRM_Account_Brands WHERE Account_ID=@ID;
END;
IF NOT EXISTS(SELECT 1 FROM @Coverage) THROW 51201,N'اختر علامة تجارية واحدة على الأقل للعميل.',1;
IF EXISTS(SELECT 1 FROM @Coverage c LEFT JOIN dbo.Brands b WITH(UPDLOCK,HOLDLOCK) ON b.ID=c.ID WHERE b.ID IS NULL OR ((ISNULL(b.IsActive,0)=0 OR ISNULL(b.IsDeleted,0)=1) AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands s WHERE s.Account_ID=@ID AND s.Brand_ID=c.ID))) THROW 51201,N'علامة تجارية غير متاحة أو غير فعالة.',1;
DECLARE @Branches table(ID int PRIMARY KEY,Brand_ID int NOT NULL);
IF @Data.exist('/row/Account_Branches')=1 BEGIN
 IF EXISTS(SELECT 1 FROM @Data.nodes('/row/Account_Branches/Branch') x(n) WHERE TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)')) IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.Branches b WHERE b.ID=TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)')))) THROW 51201,N'الفرع غير صحيح.',1;
 INSERT @Branches SELECT DISTINCT b.ID,b.BrandID FROM @Data.nodes('/row/Account_Branches/Branch') x(n) JOIN dbo.Branches b WITH(UPDLOCK,HOLDLOCK) ON b.ID=TRY_CONVERT(int,x.n.value('@ID','nvarchar(30)'));
END ELSE IF @Data.exist('/row/Branch_ID')=1 BEGIN
 IF @Branch_ID IS NOT NULL BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.Branches WHERE ID=@Branch_ID) THROW 51201,N'الفرع غير صحيح.',1;
  INSERT @Branches SELECT ID,BrandID FROM dbo.Branches WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Branch_ID;
 END;
END ELSE INSERT @Branches SELECT Branch_ID,Brand_ID FROM dbo.CRM_Account_Branches WHERE Account_ID=@ID AND Brand_ID IN(SELECT ID FROM @Coverage);
IF EXISTS(SELECT 1 FROM @Branches br JOIN dbo.Branches b ON b.ID=br.ID WHERE NOT EXISTS(SELECT 1 FROM @Coverage c WHERE c.ID=br.Brand_ID) OR ((ISNULL(b.IsActive,0)=0 OR ISNULL(b.IsDeleted,0)=1) AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Branches old WHERE old.Account_ID=@ID AND old.Branch_ID=br.ID))) THROW 51201,N'اختر فروعًا فعالة تابعة للعلامات المحددة فقط.',1;
IF EXISTS(SELECT 1 FROM dbo.JobTitle_Items i JOIN dbo.JobTitles j ON j.ID=i.JobTitle_ID JOIN dbo.Departments d ON d.ID=j.DepartmentID JOIN dbo.Branches b ON b.ID=d.BranchID WHERE i.MaintenanceCompanyID=@ID AND NOT EXISTS(SELECT 1 FROM @Coverage c WHERE c.ID=b.BrandID)) THROW 51201,N'لا يمكن إزالة علامة تجارية مستخدمة في صيانة أدوات.',1;
IF @Supplier=1 AND EXISTS(SELECT 1 FROM dbo.JobTitle_Items i JOIN dbo.JobTitles j ON j.ID=i.JobTitle_ID JOIN dbo.Departments d ON d.ID=j.DepartmentID JOIN dbo.Branches b ON b.ID=d.BranchID WHERE i.Supplier_Account_ID=@ID AND NOT EXISTS(SELECT 1 FROM @Coverage c WHERE c.ID=b.BrandID)) THROW 51201,N'لا يمكن إزالة علامة تجارية للمورد مرتبطة بأدوات.',1;
IF @Admin=0 AND @WasSupplier=1 AND (EXISTS(SELECT ID FROM @Coverage EXCEPT SELECT Brand_ID FROM dbo.CRM_Account_Brands WHERE Account_ID=@ID) OR EXISTS(SELECT Brand_ID FROM dbo.CRM_Account_Brands WHERE Account_ID=@ID EXCEPT SELECT ID FROM @Coverage)) THROW 51200,N'تغيير علامات المورد متاح لمدير النظام فقط.',1;
SELECT @Brand_ID=MIN(ID) FROM @Coverage;
SELECT @Branch_ID=MIN(ID) FROM @Branches WHERE Brand_ID=@Brand_ID;
IF @Owner_ID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Owner_ID AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51201,N'مسؤول العميل: العنصر غير متاح أو غير فعال.',1;
IF @Admin=0 BEGIN IF @ID=0 SET @Owner_ID=@Actor_ID; ELSE SELECT @Owner_ID=Owner_ID FROM dbo.CRM_Accounts WHERE ID=@ID; END;
IF @ID=0 BEGIN INSERT dbo.CRM_Accounts([Brand_ID],[Branch_ID],[Name_AR],[Name_EN],[Account_Type_ID],[Owner_ID],[Phone],[Email],[Address],[Country],[Website],[Registration_Number],[Notes],Is_Active,AddedUser) VALUES(@Brand_ID,@Branch_ID,@Name_AR,@Name_EN,@Account_Type_ID,@Owner_ID,@Phone,@Email,@Address,@Country,@Website,@Registration_Number,@Notes,@Active,@Actor_ID); SET @ID=CONVERT(int,SCOPE_IDENTITY()); END ELSE BEGIN UPDATE dbo.CRM_Accounts SET [Brand_ID]=@Brand_ID,[Branch_ID]=@Branch_ID,[Name_AR]=@Name_AR,[Name_EN]=@Name_EN,[Account_Type_ID]=@Account_Type_ID,[Owner_ID]=@Owner_ID,[Phone]=@Phone,[Email]=@Email,[Address]=@Address,[Country]=@Country,[Website]=@Website,[Registration_Number]=@Registration_Number,[Notes]=@Notes,Is_Active=@Active,Modified_User=@Actor_ID,Modified_Date=SYSDATETIME() WHERE ID=@ID; END;
DELETE br FROM dbo.CRM_Account_Branches br WHERE br.Account_ID=@ID AND NOT EXISTS(SELECT 1 FROM @Branches x WHERE x.ID=br.Branch_ID);
DELETE ab FROM dbo.CRM_Account_Brands ab WHERE ab.Account_ID=@ID AND NOT EXISTS(SELECT 1 FROM @Coverage c WHERE c.ID=ab.Brand_ID);
INSERT dbo.CRM_Account_Brands(Account_ID,Brand_ID,AddedUser) SELECT @ID,c.ID,@Actor_ID FROM @Coverage c WHERE NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands s WHERE s.Account_ID=@ID AND s.Brand_ID=c.ID);
INSERT dbo.CRM_Account_Branches(Account_ID,Brand_ID,Branch_ID,AddedUser) SELECT @ID,x.Brand_ID,x.ID,@Actor_ID FROM @Branches x WHERE NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Branches br WHERE br.Account_ID=@ID AND br.Branch_ID=x.ID);
DELETE sb FROM dbo.CRM_Supplier_Brands sb WHERE sb.Account_ID=@ID AND (@Supplier=0 OR NOT EXISTS(SELECT 1 FROM @Coverage c WHERE c.ID=sb.Brand_ID));
IF @Supplier=1 INSERT dbo.CRM_Supplier_Brands(Account_ID,Brand_ID,AddedUser) SELECT @ID,c.ID,@Actor_ID FROM @Coverage c WHERE NOT EXISTS(SELECT 1 FROM dbo.CRM_Supplier_Brands s WHERE s.Account_ID=@ID AND s.Brand_ID=c.ID);
SET @Scope=@ID;
SELECT @After=(SELECT ID,Name_AR,Name_EN,Account_Type_ID,Brand_ID,Branch_ID,Owner_ID,Phone,Email,Address,Country,Website,Registration_Number,Notes,Normalized_Name,Is_Active,Is_Deleted,AddedUser,AddedDate,Modified_User,Modified_Date,Row_Version,(SELECT sb.Brand_ID,b.Title_Ar Name_AR,b.Title_En Name_EN FROM dbo.CRM_Account_Brands sb JOIN dbo.Brands b ON b.ID=sb.Brand_ID WHERE sb.Account_ID=@ID ORDER BY sb.Brand_ID FOR XML PATH('Brand'),ROOT('Account_Brands'),TYPE),(SELECT br.Branch_ID,br.Brand_ID,b.Title_Ar Name_AR,b.Title_En Name_EN,bb.Title_Ar BrandName FROM dbo.CRM_Account_Branches br JOIN dbo.Branches b ON b.ID=br.Branch_ID JOIN dbo.Brands bb ON bb.ID=br.Brand_ID WHERE br.Account_ID=@ID ORDER BY br.Brand_ID,br.Branch_ID FOR XML PATH('Branch'),ROOT('Account_Branches'),TYPE) FROM dbo.CRM_Accounts WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE);
INSERT dbo.CRM_Activity_Logs(Actor_ID,Account_ID,Entity,Record_ID,Action,Before_Data,After_Data) VALUES(@Actor_ID,@Scope,N'Accounts',@ID,CASE WHEN @Before IS NULL THEN N'إضافة' ELSE N'تعديل' END,@Before,@After);
COMMIT; SELECT ID,Row_Version FROM dbo.CRM_Accounts WHERE ID=@ID;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK; THROW; END CATCH
END

GO

CREATE OR ALTER PROCEDURE dbo.CRM_Delete @Actor_ID int,@Entity nvarchar(80),@ID int,@Version binary(8) AS
BEGIN SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY BEGIN TRAN;
 DECLARE @lock int;EXEC @lock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
 IF @lock<0 THROW 51201,N'أعد المحاولة.',1;
 DECLARE @Scope int=NULL,@Before xml,@After xml,@Found bit=0;
 IF @Entity=N'Account_Types' BEGIN
 SELECT @Scope=NULL FROM dbo.CRM_Account_Types WHERE ID=@ID;
 IF dbo.CRM_CanAccess(@Actor_ID,@Scope)=0 THROW 51200,N'لا تملك صلاحية هذا السجل.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE ID=@ID AND Is_Deleted=0 AND Row_Version=@Version) THROW 51201,N'السجل تغير أو حُذف. حدّث الصفحة وأعد المحاولة.',1;
 IF EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WHERE ID=@ID AND System_Code='SUPPLIER') THROW 51201,N'نوع الموردين مستخدم من النظام ولا يمكن حذفه. يمكن إيقافه.',1;
 IF EXISTS(SELECT 1 FROM dbo.CRM_Accounts WHERE Account_Type_ID=@ID AND Is_Deleted=0) THROW 51201,N'لا يمكن حذف نوع عميل مرتبط بعملاء. عدّل ارتباط العملاء أولًا أو أوقف النوع.',1;
 SELECT @Before=(SELECT * FROM dbo.CRM_Account_Types WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE);
 UPDATE dbo.CRM_Account_Types SET Is_Deleted=1,Is_Active=0,Modified_User=@Actor_ID,Modified_Date=SYSDATETIME() WHERE ID=@ID;
 SELECT @After=(SELECT * FROM dbo.CRM_Account_Types WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE); SET @Found=1;
 END;
 IF @Entity=N'Contract_Types' BEGIN
 SELECT @Scope=NULL FROM dbo.CRM_Contract_Types WHERE ID=@ID;
 IF dbo.CRM_CanAccess(@Actor_ID,@Scope)=0 THROW 51200,N'لا تملك صلاحية هذا السجل.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Contract_Types WHERE ID=@ID AND Is_Deleted=0 AND Row_Version=@Version) THROW 51201,N'السجل تغير أو حُذف. حدّث الصفحة وأعد المحاولة.',1;
 SELECT @Before=(SELECT * FROM dbo.CRM_Contract_Types WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE);
 UPDATE dbo.CRM_Contract_Types SET Is_Deleted=1,Is_Active=0,Modified_User=@Actor_ID,Modified_Date=SYSDATETIME() WHERE ID=@ID;
 SELECT @After=(SELECT * FROM dbo.CRM_Contract_Types WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE); SET @Found=1;
 END;
 IF @Entity=N'Payment_Methods' BEGIN
 SELECT @Scope=NULL FROM dbo.CRM_Payment_Methods WHERE ID=@ID;
 IF dbo.CRM_CanAccess(@Actor_ID,@Scope)=0 THROW 51200,N'لا تملك صلاحية هذا السجل.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Payment_Methods WHERE ID=@ID AND Is_Deleted=0 AND Row_Version=@Version) THROW 51201,N'السجل تغير أو حُذف. حدّث الصفحة وأعد المحاولة.',1;
 SELECT @Before=(SELECT * FROM dbo.CRM_Payment_Methods WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE);
 UPDATE dbo.CRM_Payment_Methods SET Is_Deleted=1,Is_Active=0,Modified_User=@Actor_ID,Modified_Date=SYSDATETIME() WHERE ID=@ID;
 SELECT @After=(SELECT * FROM dbo.CRM_Payment_Methods WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE); SET @Found=1;
 END;
 IF @Entity=N'Accounts' BEGIN
 SELECT @Scope=ID FROM dbo.CRM_Accounts WHERE ID=@ID;
 IF dbo.CRM_CanAccess(@Actor_ID,@Scope)=0 THROW 51200,N'لا تملك صلاحية هذا السجل.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Accounts WHERE ID=@ID AND Is_Deleted=0 AND Row_Version=@Version) THROW 51201,N'السجل تغير أو حُذف. حدّث الصفحة وأعد المحاولة.',1;
 IF EXISTS(SELECT 1 FROM dbo.JobTitle_Items WHERE MaintenanceCompanyID=@ID) THROW 51201,N'لا يمكن حذف عميل مرتبط بصيانة أدوات. يمكن إيقافه.',1;
IF EXISTS(SELECT 1 FROM dbo.JobTitle_Items WHERE Supplier_Account_ID=@ID) THROW 51201,N'لا يمكن حذف مورد مرتبط بأدوات. يمكن إيقافه.',1;
 IF EXISTS(SELECT 1 FROM dbo.CRM_Contacts WHERE Account_ID=@ID AND Is_Deleted=0) THROW 51201,N'لا يمكن حذف عميل لديه جهات اتصال. احذف جهات الاتصال أو انقلها إلى عميل آخر أولًا.',1;
 SELECT @Before=(SELECT ID,Name_AR,Name_EN,Account_Type_ID,Brand_ID,Branch_ID,Owner_ID,Phone,Email,Address,Country,Website,Registration_Number,Notes,Normalized_Name,Is_Active,Is_Deleted,AddedUser,AddedDate,Modified_User,Modified_Date,Row_Version FROM dbo.CRM_Accounts WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE);
 UPDATE dbo.CRM_Accounts SET Is_Deleted=1,Is_Active=0,Modified_User=@Actor_ID,Modified_Date=SYSDATETIME() WHERE ID=@ID;
 SELECT @After=(SELECT ID,Name_AR,Name_EN,Account_Type_ID,Brand_ID,Branch_ID,Owner_ID,Phone,Email,Address,Country,Website,Registration_Number,Notes,Normalized_Name,Is_Active,Is_Deleted,AddedUser,AddedDate,Modified_User,Modified_Date,Row_Version FROM dbo.CRM_Accounts WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE); SET @Found=1;
 END;
 IF @Entity=N'Contacts' BEGIN
 SELECT @Scope=Account_ID FROM dbo.CRM_Contacts WHERE ID=@ID;
 IF dbo.CRM_CanAccess(@Actor_ID,@Scope)=0 THROW 51200,N'لا تملك صلاحية هذا السجل.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Contacts WHERE ID=@ID AND Is_Deleted=0 AND Row_Version=@Version) THROW 51201,N'السجل تغير أو حُذف. حدّث الصفحة وأعد المحاولة.',1;
 SELECT @Before=(SELECT * FROM dbo.CRM_Contacts WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE);
 UPDATE dbo.CRM_Contacts SET Is_Deleted=1,Is_Active=0,Modified_User=@Actor_ID,Modified_Date=SYSDATETIME() WHERE ID=@ID;
 SELECT @After=(SELECT * FROM dbo.CRM_Contacts WHERE ID=@ID FOR XML PATH('row'),BINARY BASE64,TYPE); SET @Found=1;
 END;
 IF @Found=0 THROW 51201,N'نوع السجل غير صحيح.',1;
 INSERT dbo.CRM_Activity_Logs(Actor_ID,Account_ID,Entity,Record_ID,Action,Before_Data,After_Data) VALUES(@Actor_ID,@Scope,@Entity,@ID,N'حذف',@Before,@After);
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH
END

GO

DROP PROCEDURE IF EXISTS dbo.Update_Maintenance_Companies_ByID;
DROP PROCEDURE IF EXISTS dbo.Update_Maintenance_Companies_IsActive_ByID;
DROP PROCEDURE IF EXISTS dbo.Update_Maintenance_Companies_IsDeleted_ByID;
DROP PROCEDURE IF EXISTS dbo.Select_Maintenance_Companies_All;
DROP PROCEDURE IF EXISTS dbo.Select_Maintenance_Companies_ByID;
DROP PROCEDURE IF EXISTS dbo.Insert_Maintenance_Companies;

GO

IF OBJECT_ID('dbo.Maintenance_Companies','U') IS NOT NULL BEGIN
 IF EXISTS(SELECT 1 FROM sys.sql_expression_dependencies WHERE referenced_id=OBJECT_ID('dbo.Maintenance_Companies')) OR EXISTS(SELECT 1 FROM sys.foreign_keys WHERE referenced_object_id=OBJECT_ID('dbo.Maintenance_Companies')) THROW 51201,N'يوجد اعتماد غير مراجع على شركات الصيانة القديمة.',1;
 DROP TABLE dbo.Maintenance_Companies;
END;

GO
