SET XACT_ABORT ON;
IF DB_NAME()<>'Prosto_Live' OR SERVERPROPERTY('MachineName')<>HOST_NAME() THROW 52110,'Local development only',1;
BEGIN TRAN;
DECLARE @actor int=(SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY CASE WHEN UserName='admin' THEN 0 ELSE 1 END,ID);
IF @actor IS NULL THROW 52111,'No active admin',1;

-- Synthetic examples, restricted to the verified local brand. Existing catalogues are never overwritten.
SET NOCOUNT ON;
IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(UPDLOCK,HOLDLOCK) WHERE ID=29 AND Title_Ar=N'بروستو' AND IsActive=1 AND IsDeleted=0) THROW 52300,'Unexpected brand',1;
IF OBJECT_ID('dbo.DemoAcademyProsto','U') IS NULL CREATE TABLE dbo.DemoAcademyProsto(NodeID int PRIMARY KEY,VersionID int NULL);
IF EXISTS(SELECT 1 FROM dbo.DemoAcademyProsto m JOIN dbo.AcademyStructure a ON a.ID=m.NodeID WHERE a.Archived=0)
BEGIN COMMIT; RETURN; END;
IF EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE BrandID=29 AND Kind IN ('family','job','grade','path') AND Archived=0)
 THROW 52301,'Review existing catalogue first',1;
DECLARE @defs TABLE(k int PRIMARY KEY,kind varchar(16),p int,t int,ar nvarchar(150),en nvarchar(150),da nvarchar(500),de nvarchar(500),dep nvarchar(500),st nvarchar(500),node int);
INSERT @defs(k,kind,p,t,ar,en,da,de,dep,st) VALUES
(1,'family',0,0,N'إنتاج الطعام',N'Food Production',N'تجهيز الطعام والطهي ومتابعة جودة الإنتاج',N'Food preparation, cooking and production quality',N'',N''),
(2,'job',1,0,N'طباخ',N'Cook',N'تجهيز الطلبات داخل المطبخ',N'Prepare food orders in the kitchen',N'المطبخ',N'إعداد الساندوش'),
(3,'grade',2,0,N'مبتدئ',N'Junior',N'أداء مهام طباخ تحت الإشراف',N'Perform Cook duties under supervision',N'المطبخ',N''),
(4,'grade',2,0,N'متقدم',N'Senior',N'تنفيذ مهام طباخ باستقلالية ومساندة الزملاء',N'Perform Cook duties independently and support colleagues',N'المطبخ',N'تطحين الستربس|تطحين بروستد|تطحين بروستيد|ثلاجات المركزية'),
(5,'job',1,0,N'عامل القلايات',N'Fry Cook',N'متابعة القلي وجودة المنتج',N'Monitor frying and product quality',N'القلايات',N''),
(6,'grade',5,0,N'مبتدئ',N'Junior',N'أداء مهام عامل القلايات تحت الإشراف',N'Perform Fry Cook duties under supervision',N'القلايات',N''),
(7,'grade',5,0,N'متقدم',N'Senior',N'تنفيذ مهام عامل القلايات باستقلالية ومساندة الزملاء',N'Perform Fry Cook duties independently and support colleagues',N'القلايات',N''),
(8,'job',1,0,N'محضّر الستربس',N'Strips Preparation Cook',N'تجهيز قطع الدجاج قبل القلي',N'Prepare chicken strips before frying',N'تطحين الستربس',N''),
(9,'grade',8,0,N'مبتدئ',N'Junior',N'أداء مهام محضّر الستربس تحت الإشراف',N'Perform Strips Preparation Cook duties under supervision',N'تطحين الستربس',N''),
(10,'grade',8,0,N'متقدم',N'Senior',N'تنفيذ مهام محضّر الستربس باستقلالية ومساندة الزملاء',N'Perform Strips Preparation Cook duties independently and support colleagues',N'تطحين الستربس',N''),
(11,'job',1,0,N'مشرف المطبخ',N'Kitchen Supervisor',N'تنظيم التحضير والطهي ومتابعة الفريق',N'Coordinate preparation, cooking and team activities',N'المطبخ|القلايات|تطحين الستربس',N'*'),
(12,'grade',11,0,N'مبتدئ',N'Junior',N'أداء مهام مشرف المطبخ تحت الإشراف',N'Perform Kitchen Supervisor duties under supervision',N'المطبخ|القلايات|تطحين الستربس',N''),
(13,'grade',11,0,N'متقدم',N'Senior',N'تنفيذ مهام مشرف المطبخ باستقلالية ومساندة الزملاء',N'Perform Kitchen Supervisor duties independently and support colleagues',N'المطبخ|القلايات|تطحين الستربس',N''),
(14,'family',0,0,N'خدمة الضيوف',N'Guest Service',N'استقبال الطلبات وتجهيزها وتسليمها',N'Take, pack and hand over guest orders',N'',N''),
(15,'job',14,0,N'مجهّز طلبات',N'Order Packer',N'تجهيز الطلبات ومطابقتها قبل التسليم',N'Prepare and verify orders before handover',N'اللاين الامامي',N'تحضير وتعبئة الطلبات'),
(16,'grade',15,0,N'مبتدئ',N'Junior',N'أداء مهام مجهّز طلبات تحت الإشراف',N'Perform Order Packer duties under supervision',N'اللاين الامامي',N''),
(17,'grade',15,0,N'متقدم',N'Senior',N'تنفيذ مهام مجهّز طلبات باستقلالية ومساندة الزملاء',N'Perform Order Packer duties independently and support colleagues',N'اللاين الامامي',N'تسليم الطلبات'),
(18,'job',14,0,N'أمين صندوق',N'Cashier',N'استقبال الطلبات وتحصيل المدفوعات',N'Take orders and collect payments',N'اللاين الامامي',N'الكاش'),
(19,'grade',18,0,N'مبتدئ',N'Junior',N'أداء مهام أمين صندوق تحت الإشراف',N'Perform Cashier duties under supervision',N'اللاين الامامي',N''),
(20,'grade',18,0,N'متقدم',N'Senior',N'تنفيذ مهام أمين صندوق باستقلالية ومساندة الزملاء',N'Perform Cashier duties independently and support colleagues',N'اللاين الامامي',N'تسليم الطلبات'),
(21,'job',14,0,N'مضيف الصالة',N'Dining Room Host',N'متابعة خدمة الضيوف داخل الصالة',N'Look after guests in the dining room',N'الصالة',N''),
(22,'grade',21,0,N'مبتدئ',N'Junior',N'أداء مهام مضيف الصالة تحت الإشراف',N'Perform Dining Room Host duties under supervision',N'الصالة',N''),
(23,'grade',21,0,N'متقدم',N'Senior',N'تنفيذ مهام مضيف الصالة باستقلالية ومساندة الزملاء',N'Perform Dining Room Host duties independently and support colleagues',N'الصالة',N''),
(24,'job',14,0,N'مشرف خدمة الضيوف',N'Guest Service Supervisor',N'تنظيم فريق الخدمة والصندوق',N'Coordinate the guest service and cashier teams',N'اللاين الامامي|الصالة',N'*'),
(25,'grade',24,0,N'مبتدئ',N'Junior',N'أداء مهام مشرف خدمة الضيوف تحت الإشراف',N'Perform Guest Service Supervisor duties under supervision',N'اللاين الامامي|الصالة',N''),
(26,'grade',24,0,N'متقدم',N'Senior',N'تنفيذ مهام مشرف خدمة الضيوف باستقلالية ومساندة الزملاء',N'Perform Guest Service Supervisor duties independently and support colleagues',N'اللاين الامامي|الصالة',N''),
(27,'family',0,0,N'المخزون والتخزين',N'Inventory and Storage',N'استلام المواد وحفظها وصرفها',N'Receive, store and issue supplies',N'',N''),
(28,'job',27,0,N'أمين مستودع',N'Storekeeper',N'متابعة المخزون والاستلام والصرف',N'Track stock, receipts and issues',N'المستودعات',N''),
(29,'grade',28,0,N'مبتدئ',N'Junior',N'أداء مهام أمين مستودع تحت الإشراف',N'Perform Storekeeper duties under supervision',N'المستودعات',N''),
(30,'grade',28,0,N'متقدم',N'Senior',N'تنفيذ مهام أمين مستودع باستقلالية ومساندة الزملاء',N'Perform Storekeeper duties independently and support colleagues',N'المستودعات',N''),
(31,'job',27,0,N'مسؤول التبريد',N'Cold Storage Operator',N'متابعة حفظ المواد المبردة',N'Monitor chilled storage',N'الثلاجات المركزية',N''),
(32,'grade',31,0,N'مبتدئ',N'Junior',N'أداء مهام مسؤول التبريد تحت الإشراف',N'Perform Cold Storage Operator duties under supervision',N'الثلاجات المركزية',N''),
(33,'grade',31,0,N'متقدم',N'Senior',N'تنفيذ مهام مسؤول التبريد باستقلالية ومساندة الزملاء',N'Perform Cold Storage Operator duties independently and support colleagues',N'الثلاجات المركزية',N''),
(34,'job',27,0,N'مشرف المخزون',N'Inventory Supervisor',N'تنظيم الجرد ومتابعة التخزين',N'Coordinate stock counts and storage',N'المستودعات|الثلاجات المركزية',N''),
(35,'grade',34,0,N'مبتدئ',N'Junior',N'أداء مهام مشرف المخزون تحت الإشراف',N'Perform Inventory Supervisor duties under supervision',N'المستودعات|الثلاجات المركزية',N''),
(36,'grade',34,0,N'متقدم',N'Senior',N'تنفيذ مهام مشرف المخزون باستقلالية ومساندة الزملاء',N'Perform Inventory Supervisor duties independently and support colleagues',N'المستودعات|الثلاجات المركزية',N''),
(37,'family',0,0,N'النظافة والتعقيم',N'Cleaning and Sanitation',N'نظافة مواقع التحضير والأدوات',N'Keep preparation areas and utensils clean',N'',N''),
(38,'job',37,0,N'عامل نظافة المطبخ',N'Kitchen Steward',N'غسل الأدوات وتنظيف مواقع العمل',N'Wash utensils and clean work areas',N'المطبخ',N'المجلى'),
(39,'grade',38,0,N'مبتدئ',N'Junior',N'أداء مهام عامل نظافة المطبخ تحت الإشراف',N'Perform Kitchen Steward duties under supervision',N'المطبخ',N''),
(40,'grade',38,0,N'متقدم',N'Senior',N'تنفيذ مهام عامل نظافة المطبخ باستقلالية ومساندة الزملاء',N'Perform Kitchen Steward duties independently and support colleagues',N'المطبخ',N'الارضيات والجدران');
DECLARE @k int=1,@kind varchar(16),@p int,@ar nvarchar(150),@en nvarchar(150),@da nvarchar(500),@de nvarchar(500),@dep nvarchar(500),@st nvarchar(500),@node int,@xml xml,@v int;
DECLARE @out TABLE(ID int);
WHILE @k<=40
BEGIN
 SELECT @kind=a.kind,@p=p.node,@ar=a.ar,@en=a.en,@da=a.da,@de=a.de,@dep=a.dep,@st=a.st,@v=NULL
 FROM @defs a LEFT JOIN @defs p ON p.k=a.p WHERE a.k=@k;
 DELETE FROM @out;
 INSERT @out EXEC dbo.AcademyStructureSave @actor,29,@kind,0,0,'save',@ar,@en,@da,@de,@p,NULL,@k,1;
 SELECT @node=ID FROM @out;
 UPDATE @defs SET node=@node WHERE k=@k;
 INSERT dbo.DemoAcademyProsto VALUES(@node,@v);
 SET @k+=1;
END;
COMMIT;
