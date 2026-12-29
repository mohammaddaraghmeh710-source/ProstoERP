# Runs only in the existing isolated customer/employee ASP.NET fixture.
if($builder.InitialCatalog -notmatch '^Prosto_Customer_Test_[a-f0-9]{32}$'){throw 'Synthetic database required.'}
Sql @'
UPDATE News SET IsActive=0;
INSERT News(Brand_ID,Title_AR,Title_En,Brief_Ar,Brief_En,Details,Details_EN,[Date],Item_Order,AddedUser,AddedDate,IsActive,IsDeleted)
SELECT 1,N'خبر قائمة '+CONVERT(nvarchar(10),n),'PORTAL_NEWS_'+CONVERT(varchar(10),n),N'ملخص',N'Brief',N'<p>نص عربي</p>','<p>English text</p>',DATEADD(day,n,'20261001'),n,1,GETDATE(),1,0 FROM (VALUES(1),(2),(3),(4),(5))x(n);
INSERT News(Brand_ID,Title_AR,Title_En,Brief_Ar,[Date],Item_Order,AddedUser,AddedDate,IsActive,IsDeleted) VALUES(2,N'خبر علامة أخرى','FOREIGN_BRAND_NEWS',N'ملخص',GETDATE(),1,1,GETDATE(),1,0);
'@
[void](Login)
$customerHomeHtml=Page '/CustomerPortal/Dashboard.aspx'
Assert ([regex]::Matches($customerHomeHtml,'<article\b[^>]*class="portal-news-item"').Count -eq 3 -and $customerHomeHtml -match 'href="News.aspx"' -and $customerHomeHtml -notmatch 'id="customerCircularTable"') 'Customer home has three news items, all-news link and no embedded circular table'
$all=Page '/CustomerPortal/News.aspx'
Assert ([regex]::Matches($all,'<article\b[^>]*class="portal-news-item"').Count -eq 5 -and $all -match 'data-news-name-filter' -and $all -match 'data-news-brand-filter' -and $all -notmatch 'FOREIGN_BRAND_NEWS') 'All customer news use current brand authorization and local name/brand controls'
$circular=Page '/CustomerPortal/Circulars.aspx'
Assert ($hostObject.Status -eq 200 -and $circular -match 'id="customerCircularTable"' -and $circular -match 'data-circular-read-filter' -and $circular -match 'circular-reader.js') 'Customer menu opens a standalone circular table with filters and the protected modal reader'
$employee=Page '/Modules/Employees/Dashboard.aspx?newsTestActor=2'
Assert ([regex]::Matches($employee,'<article\b[^>]*class="portal-news-item"').Count -eq 3 -and $employee -match '/Modules/Employees/News.aspx') 'Employee home has exactly three current-brand news items'
$employeeAll=Page '/Modules/Employees/News.aspx?newsTestActor=2'
Assert ([regex]::Matches($employeeAll,'<article\b[^>]*class="portal-news-item"').Count -eq 5 -and $employeeAll -match 'data-news-name-filter' -and $employeeAll -notmatch 'data-news-brand-filter|FOREIGN_BRAND_NEWS') 'Employee all-news page has name search only and cannot expose another brand'
$employeeCirculars=Page '/Modules/Circulars/Index.aspx?newsTestActor=2'
Assert ($employeeCirculars -match '<select[^>]*data-circular-unread-filter' -and $employeeCirculars -match '>مقروء</option>' -and $employeeCirculars -match '>غير مقروء</option>') 'Employee circular read status uses a three-state dropdown'
[IO.File]::WriteAllText((Join-Path $output 'news-list.html'),$all,[Text.UTF8Encoding]::new($true))
[IO.File]::WriteAllText((Join-Path $output 'circulars.html'),$circular,[Text.UTF8Encoding]::new($true))
