SET XACT_ABORT ON;
IF OBJECT_ID('dbo.SplashScreens','U') IS NULL
BEGIN
 CREATE TABLE dbo.SplashScreens(
  ID int IDENTITY PRIMARY KEY, Rev int NOT NULL DEFAULT 1,
  Ar nvarchar(150) NOT NULL, En nvarchar(150) NOT NULL,
  Brands nvarchar(max) NOT NULL CHECK(ISJSON(Brands)=1), Roles nvarchar(max) NOT NULL CHECK(ISJSON(Roles)=1),
  Link nvarchar(1500) NULL, ImageBytes varbinary(max) NOT NULL, Mime varchar(10) NOT NULL CHECK(Mime IN ('image/jpeg','image/png')),
  Starts datetime2(0) NULL, Ends datetime2(0) NULL,
  Frequency varchar(8) NOT NULL CONSTRAINT CK_SplashScreens_Frequency CHECK(Frequency IN ('login','daily','once','prelogin')),
  Enabled bit NOT NULL, Deleted bit NOT NULL DEFAULT 0, Actor int NOT NULL, Updated datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  CHECK((Starts IS NULL AND Ends IS NULL) OR (Starts IS NOT NULL AND Ends IS NOT NULL AND Starts<Ends))
 );
 CREATE TABLE dbo.SplashViews(
  ScreenID int NOT NULL REFERENCES dbo.SplashScreens(ID),UserID int NOT NULL,
  Slot varchar(70) NOT NULL, SeenUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  PRIMARY KEY(ScreenID,UserID,Slot)
 );
END
GO
-- Older installations used a SQL-generated name for the column check.
IF OBJECT_ID('dbo.CK_SplashScreens_Frequency','C') IS NULL
BEGIN
 DECLARE @legacy sysname;
 SELECT @legacy=name FROM sys.check_constraints
 WHERE parent_object_id=OBJECT_ID('dbo.SplashScreens')
   AND parent_column_id=COLUMNPROPERTY(OBJECT_ID('dbo.SplashScreens'),'Frequency','ColumnId')
   AND is_system_named=1 AND definition LIKE '%daily%' AND definition LIKE '%login%' AND definition LIKE '%once%';
 IF @legacy IS NOT NULL
 BEGIN
  DECLARE @ddl nvarchar(512)=N'ALTER TABLE dbo.SplashScreens DROP CONSTRAINT '+QUOTENAME(@legacy);
  EXEC sys.sp_executesql @ddl;
 END
 ALTER TABLE dbo.SplashScreens WITH CHECK ADD CONSTRAINT CK_SplashScreens_Frequency
  CHECK(Frequency IN ('login','daily','once','prelogin'));
END
GO
-- Portal campaigns use portal audiences only. No existing campaign gains customers.
-- Leave restricted legacy employee audiences intact until an administrator edits them.
CREATE OR ALTER PROCEDURE dbo.SplashSave
 @Actor int,@Id int,@Rev int,@Op varchar(8),@Ar nvarchar(150)=NULL,@En nvarchar(150)=NULL,
 @Brands nvarchar(max)=NULL,@Roles nvarchar(max)=NULL,@Link nvarchar(1500)=NULL,@Photo varbinary(max)=NULL,@Mime varchar(10)=NULL,
 @Starts datetime2(0)=NULL,@Ends datetime2(0)=NULL,@Frequency varchar(8)=NULL,@Enabled bit=NULL
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRAN;
 DECLARE @lock int;
 EXEC @lock=sys.sp_getapplock @Resource='SplashSchedule',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=5000;
 IF @lock<0 THROW 51821,'busy',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51822,'forbidden',1;
 IF (@Id=0 AND @Op<>'save') OR (@Id<>0 AND NOT EXISTS(SELECT 1 FROM dbo.SplashScreens WHERE ID=@Id AND Rev=@Rev AND Deleted=0)) THROW 51821,'stale',1;
 IF @Op='delete'
  UPDATE dbo.SplashScreens SET Deleted=1,Enabled=0,Rev=Rev+1,Actor=@Actor,Updated=SYSUTCDATETIME() WHERE ID=@Id;
 ELSE
 BEGIN
  IF @Op='toggle'
   SELECT @Starts=Starts,@Ends=Ends,@Enabled=1-Enabled,@Brands=Brands,@Roles=Roles,@Frequency=Frequency FROM dbo.SplashScreens WHERE ID=@Id;
  IF @Frequency='prelogin'
   SELECT @Brands=N'[]',@Roles=N'[]';
  ELSE IF (@Op='save' OR @Enabled=1) AND (
   NOT EXISTS(SELECT 1 FROM OPENJSON(@Brands)) OR NOT EXISTS(SELECT 1 FROM OPENJSON(@Roles))
   OR EXISTS(SELECT 1 FROM OPENJSON(@Brands) j WHERE NOT EXISTS(SELECT 1 FROM dbo.Brands b WHERE b.ID=TRY_CONVERT(int,j.value) AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0))
   OR (@Op='save' AND (LEFT(@Roles,1)<>'[' OR EXISTS(SELECT 1 FROM OPENJSON(@Roles) j WHERE j.type<>1 OR j.value NOT IN ('employee','customer'))))
  ) THROW 51823,'audience',1;
  IF @Enabled=1 AND EXISTS(SELECT 1 FROM dbo.SplashScreens WITH(UPDLOCK,HOLDLOCK)
    WHERE Deleted=0 AND Enabled=1 AND ID<>@Id AND (@Starts IS NULL OR Ends IS NULL OR @Starts<Ends) AND (@Ends IS NULL OR Starts IS NULL OR @Ends>Starts))
   THROW 51824,'overlap',1;
  IF @Op='toggle'
   UPDATE dbo.SplashScreens SET Enabled=@Enabled,Rev=Rev+1,Actor=@Actor,Updated=SYSUTCDATETIME() WHERE ID=@Id;
  ELSE IF @Id=0
  BEGIN
   INSERT dbo.SplashScreens(Ar,En,Brands,Roles,Link,ImageBytes,Mime,Starts,Ends,Frequency,Enabled,Actor)
   VALUES(@Ar,@En,@Brands,@Roles,@Link,@Photo,@Mime,@Starts,@Ends,@Frequency,@Enabled,@Actor);
   SET @Id=SCOPE_IDENTITY();
  END
  ELSE
   UPDATE dbo.SplashScreens SET Ar=@Ar,En=@En,Brands=@Brands,Roles=@Roles,Link=@Link,ImageBytes=COALESCE(@Photo,ImageBytes),Mime=COALESCE(@Mime,Mime),
    Starts=@Starts,Ends=@Ends,Frequency=@Frequency,Enabled=@Enabled,Actor=@Actor,Updated=SYSUTCDATETIME(),Rev=Rev+1 WHERE ID=@Id;
 END
 COMMIT;
 SELECT @Id;
END
GO
CREATE OR ALTER PROCEDURE dbo.SplashClaim @Actor int,@Login binary(32),@CustomerStamp uniqueidentifier=NULL
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 DECLARE @now datetime2=CONVERT(datetime2,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'Jordan Standard Time'),
         @id int,@slot varchar(70),@brand int,@role int,@audience varchar(8)='employee';
 IF @CustomerStamp IS NULL
  SELECT @brand=u.Brand_ID,@role=u.Type
  FROM dbo.UsersMembers u JOIN dbo.Users_Types t ON t.ID=u.Type
  WHERE u.ID=@Actor AND u.Type NOT IN (1,7) AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0
   AND t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0;
 ELSE
 BEGIN
  SET @audience='customer';
  SELECT @brand=a.Brand_ID
  FROM dbo.Customer_Logins l JOIN dbo.CRM_Accounts a ON a.ID=l.AccountID
  WHERE l.AccountID=@Actor AND l.SecurityStamp=@CustomerStamp AND l.IsActive=1 AND a.Is_Active=1 AND a.Is_Deleted=0;
 END
 BEGIN TRAN;
 SELECT TOP(1) @id=s.ID,@slot=CASE WHEN @CustomerStamp IS NULL THEN '' ELSE 'c:' END+
   CASE Frequency WHEN 'once' THEN 'once' WHEN 'daily' THEN CONVERT(varchar(10),@now,23) ELSE CONVERT(varchar(64),@Login,2) END
 FROM dbo.SplashScreens s WITH(HOLDLOCK)
 WHERE s.Deleted=0 AND s.Enabled=1 AND s.Frequency<>'prelogin' AND @Login IS NOT NULL
 AND (s.Starts IS NULL OR (s.Starts<=@now AND @now<s.Ends))
 AND EXISTS(SELECT 1 FROM OPENJSON(s.Roles) j WHERE (j.type=1 AND j.value=@audience) OR (j.type=2 AND TRY_CONVERT(int,j.value)=@role))
 AND EXISTS(SELECT 1 FROM OPENJSON(s.Brands) j JOIN dbo.Brands b ON b.ID=TRY_CONVERT(int,j.value)
            WHERE b.ID=@brand AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0)
 ORDER BY s.ID DESC;
 IF @id IS NOT NULL AND @slot IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.SplashViews WITH(UPDLOCK,HOLDLOCK) WHERE ScreenID=@id AND UserID=@Actor AND Slot=@slot)
  INSERT dbo.SplashViews(ScreenID,UserID,Slot) VALUES(@id,@Actor,@slot);
 ELSE SET @id=NULL;
 SELECT ID,Ar,En,Link,Mime,ImageBytes,5 AS Seconds FROM dbo.SplashScreens WHERE ID=@id;
 COMMIT;
END
GO
-- No client-selected ID or audience. Only explicitly public, currently scheduled artwork.
CREATE OR ALTER PROCEDURE dbo.SplashBeforeLogin
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @now datetime2=CONVERT(datetime2,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'Jordan Standard Time');
 SELECT TOP(1) Ar,En,Link,Mime,ImageBytes FROM dbo.SplashScreens
 WHERE Frequency='prelogin' AND Enabled=1 AND Deleted=0 AND Brands=N'[]' AND Roles=N'[]'
 AND (Starts IS NULL OR (Starts<=@now AND @now<Ends))
 ORDER BY ID DESC;
END
