-- Apply after 008_Audience_Procedures.sql. Replaces only the save procedure; existing rows are preserved.
ALTER PROCEDURE dbo.Save_Information_Page
 @Actor int,@ID int,@ExpectedVersion int,
 @TitleAr nvarchar(250),@TitleEn nvarchar(250),@SummaryAr nvarchar(2000),@SummaryEn nvarchar(2000),
 @DetailsAr nvarchar(max),@DetailsEn nvarchar(max),@Order int,@Published bit,
 @Mode varchar(10),@StartUtc datetime2(0)=NULL,@EndUtc datetime2(0)=NULL,
 @AllTypes bit=NULL,@Roles xml=NULL,@ExpectedAccessRevision int=NULL,@Brands xml=NULL,
 @Audience varchar(10)=NULL,@AllCustomers bit=NULL,@Customers xml=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Name nvarchar(500),@Now datetime2(0)=SYSUTCDATETIME(),@Version int,@Action varchar(10),@WriteVersion bit=1;
 SELECT @Name=COALESCE(NULLIF(FullName_Ar,N''),NULLIF(FullName_En,N''),CONVERT(nvarchar(20),ID))
 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Name IS NULL THROW 51600,N'إدارة الصفحات لمدير النظام فقط.',1;
 IF @Audience IS NOT NULL AND (@AllTypes IS NULL OR @AllCustomers IS NULL OR @ExpectedAccessRevision IS NULL) THROW 51600,N'أعد تحميل إعدادات الجمهور قبل الحفظ.',1;
 IF @ID=0 AND @Brands IS NULL THROW 51600,N'اختر علامة تجارية واحدة على الأقل.',1;
 IF @Brands IS NOT NULL AND (@AllTypes IS NULL OR @ExpectedAccessRevision IS NULL)
  THROW 51600,N'أعد تحميل إعدادات صلاحيات الاطلاع قبل الحفظ.',1;
 IF NULLIF(LTRIM(RTRIM(@TitleAr)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@TitleEn)),N'') IS NULL
 OR NULLIF(LTRIM(RTRIM(@SummaryAr)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@SummaryEn)),N'') IS NULL
 OR NULLIF(LTRIM(RTRIM(@DetailsAr)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@DetailsEn)),N'') IS NULL
 OR @Order IS NULL OR @Order<0 OR @Published IS NULL
 THROW 51600,N'أدخل العنوان والملخص والتفاصيل باللغتين وترتيبًا صحيحًا.',1;
 IF @Mode IS NULL OR @Mode NOT IN('immediate','scheduled') THROW 51600,N'اختر طريقة النشر.',1;
 IF @Mode='scheduled' AND (@StartUtc IS NULL OR @EndUtc IS NULL OR @EndUtc<=@StartUtc)
 THROW 51600,N'النشر المجدول يتطلب تاريخ بداية ونهاية لاحقًا للبداية.',1;
 IF @Mode='immediate' BEGIN SET @StartUtc=NULL; SET @EndUtc=NULL; END;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF @ID=0
 BEGIN
  IF @ExpectedVersion IS NULL OR @ExpectedVersion<>0 THROW 51600,N'رقم الإصدار غير صحيح.',1;
  SET @Version=1; SET @Action='create';
  INSERT dbo.Information_Pages(Title_Ar,Title_En,Summary_Ar,Summary_En,Details_Ar,Details_En,Item_Order,
  IsPublished,PublishMode,StartUtc,EndUtc,VersionNumber,CreatedBy,CreatedUtc)
  VALUES(@TitleAr,@TitleEn,@SummaryAr,@SummaryEn,@DetailsAr,@DetailsEn,@Order,@Published,@Mode,@StartUtc,@EndUtc,1,@Actor,@Now);
  SET @ID=CONVERT(int,SCOPE_IDENTITY());
 END
 ELSE
 BEGIN
  SELECT @Version=VersionNumber FROM dbo.Information_Pages WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID AND IsDeleted=0;
  IF @Version IS NULL THROW 51600,N'الصفحة غير موجودة أو محذوفة.',1;
  IF @ExpectedVersion IS NULL OR @Version<>@ExpectedVersion THROW 51600,N'تم تعديل الصفحة بواسطة مستخدم آخر. أعد فتحها قبل الحفظ.',1;
  IF NOT EXISTS(SELECT CONVERT(varbinary(max),@TitleAr),CONVERT(varbinary(max),@TitleEn),CONVERT(varbinary(max),@SummaryAr),CONVERT(varbinary(max),@SummaryEn),CONVERT(varbinary(max),@DetailsAr),CONVERT(varbinary(max),@DetailsEn),@Order,@Published,@Mode,@StartUtc,@EndUtc
    EXCEPT SELECT CONVERT(varbinary(max),Title_Ar),CONVERT(varbinary(max),Title_En),CONVERT(varbinary(max),Summary_Ar),CONVERT(varbinary(max),Summary_En),CONVERT(varbinary(max),Details_Ar),CONVERT(varbinary(max),Details_En),Item_Order,IsPublished,PublishMode,StartUtc,EndUtc
    FROM dbo.Information_Pages WHERE ID=@ID) SET @WriteVersion=0;
  IF @WriteVersion=1 BEGIN
  SET @Version=@Version+1; SET @Action='update';
  UPDATE dbo.Information_Pages SET Title_Ar=@TitleAr,Title_En=@TitleEn,Summary_Ar=@SummaryAr,Summary_En=@SummaryEn,
  Details_Ar=@DetailsAr,Details_En=@DetailsEn,Item_Order=@Order,IsPublished=@Published,PublishMode=@Mode,
  StartUtc=@StartUtc,EndUtc=@EndUtc,VersionNumber=@Version,ModifiedBy=@Actor,ModifiedUtc=@Now WHERE ID=@ID;
  END;
 END;
 IF @WriteVersion=1 BEGIN
 INSERT dbo.Information_Page_Versions
 (PageID,VersionNumber,Title_Ar,Title_En,Summary_Ar,Summary_En,Details_Ar,Details_En,Item_Order,IsPublished,PublishMode,StartUtc,EndUtc,IsDeleted,Action,ActorID,ActorName,OccurredUtc)
 SELECT ID,VersionNumber,Title_Ar,Title_En,Summary_Ar,Summary_En,Details_Ar,Details_En,Item_Order,IsPublished,PublishMode,StartUtc,EndUtc,IsDeleted,@Action,@Actor,@Name,@Now
 FROM dbo.Information_Pages WHERE ID=@ID;
 INSERT dbo.Information_Page_Logs(PageID,VersionNumber,Action,ActorID,ActorName,OccurredUtc)
 VALUES(@ID,@Version,@Action,@Actor,@Name,@Now);
 END;
 IF @AllTypes IS NOT NULL
 EXEC dbo.Save_Information_Page_Access @Actor=@Actor,@ID=@ID,@ExpectedRevision=@ExpectedAccessRevision,@AllTypes=@AllTypes,@Roles=@Roles,@Brands=@Brands,@Audience=@Audience,@AllCustomers=@AllCustomers,@Customers=@Customers;
 COMMIT;
 SELECT @ID ID,@Version VersionNumber;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
