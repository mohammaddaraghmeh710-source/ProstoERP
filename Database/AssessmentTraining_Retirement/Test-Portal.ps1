param([switch]$KeepDatabase,[switch]$PresentationOnly)
$ErrorActionPreference='Stop'
if($PSVersionTable.PSEdition -eq 'Core'){throw 'Run this System.Web test with Windows PowerShell 5.1 (powershell.exe), not pwsh.'}
Add-Type -AssemblyName System.Web
$root=[IO.Path]::GetFullPath((Join-Path 'C:/Projects/ERPProsto/ERP_Prosto/Database/Correspondence' '../..'))
$portal=Join-Path $root 'Portal'
$config=[xml](Get-Content -LiteralPath (Join-Path $portal 'Web.config'))
$source=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($source.DataSource -notin @('localhost','.','(local)')){throw 'Only local SQL Server is supported.'}
$name='Prosto_CorrespondenceWorkspace_Test_'+[guid]::NewGuid().ToString('N')
$master=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$master['Initial Catalog']='master'
$test=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$test['Initial Catalog']=$name
$stage=[IO.Path]::GetFullPath((Join-Path $root ('../tmp/correspondence-workspace-'+[guid]::NewGuid().ToString('N'))))
$output=[IO.Path]::GetFullPath((Join-Path $root '../tmp/employee-portal-results'));[void][IO.Directory]::CreateDirectory($output)
function Query([string]$connection,[string]$sql,[hashtable]$parameters=@{}){
 $cn=[Data.SqlClient.SqlConnection]::new($connection)
 try{$cn.Open();$cmd=$cn.CreateCommand();$cmd.CommandText=$sql;$cmd.CommandTimeout=120;foreach($key in $parameters.Keys){[void]$cmd.Parameters.AddWithValue($key,$parameters[$key])};$dt=[Data.DataTable]::new();[void]([Data.SqlClient.SqlDataAdapter]::new($cmd)).Fill($dt);return ,$dt}finally{$cn.Dispose()}
}
function Assert([bool]$ok,[string]$message){if(!$ok){throw $message};"PASS: $message"}
function Attribute([string]$html,[string]$name){$m=[regex]::Match($html,'\b'+[regex]::Escape($name)+'\s*=\s*(["''])(.*?)\1','Singleline,IgnoreCase');return [Web.HttpUtility]::HtmlDecode($m.Groups[2].Value)}
function Values([string]$html){
 $data=@{}
 foreach($input in [regex]::Matches($html,'<input\b[^>]*>','IgnoreCase')){$tag=$input.Value;$key=Attribute $tag 'name';$kind=Attribute $tag 'type';if(!$key -or $kind -in @('file','submit','button','reset')){continue};if($kind -in @('checkbox','radio') -and $tag -notmatch '\bchecked\b'){continue};$data[$key]=Attribute $tag 'value'}
 foreach($textarea in [regex]::Matches($html,'<textarea\b([^>]*)>(.*?)</textarea>','Singleline,IgnoreCase')){$key=Attribute $textarea.Groups[1].Value 'name';if($key){$data[$key]=[Web.HttpUtility]::HtmlDecode($textarea.Groups[2].Value)}}
 foreach($select in [regex]::Matches($html,'<select\b([^>]*)>(.*?)</select>','Singleline,IgnoreCase')){$key=Attribute $select.Groups[1].Value 'name';$options=@([regex]::Matches($select.Groups[2].Value,'<option\b([^>]*)>(.*?)</option>','Singleline,IgnoreCase'));$chosen=@($options|Where-Object {$_.Groups[1].Value -match '\bselected\b'});if(!$chosen.Count -and $options.Count){$chosen=@($options[0])};if($key -and $chosen.Count){$data[$key]=Attribute $chosen[0].Groups[1].Value 'value'}}
 return $data
}
function Page([string]$url){
 $html=$script:hostObject.Request($url,$null,$false)
 if($script:hostObject.Status -ge 500 -or $html -match 'Server Error|Parser Error|Compilation Error'){[IO.File]::WriteAllText((Join-Path $output 'error.html'),$html);throw 'Page rendering failed; see tmp/employee-portal-results/error.html'}
 return $html
}
function DecodeDelta([string]$delta){
 $items=@();$offset=0
 while($offset -lt $delta.Length){$end=$delta.IndexOf('|',$offset);if($end -lt 0){throw 'Invalid AJAX delta length.'};$length=[int]$delta.Substring($offset,$end-$offset);$offset=$end+1;$end=$delta.IndexOf('|',$offset);$kind=$delta.Substring($offset,$end-$offset);$offset=$end+1;$end=$delta.IndexOf('|',$offset);$id=$delta.Substring($offset,$end-$offset);$offset=$end+1;if($offset+$length -ge $delta.Length){throw 'Truncated AJAX delta.'};$value=$delta.Substring($offset,$length);$offset+=$length+1;$items+=@{Kind=$kind;ID=$id;Value=$value}}
 return $items
}
function Client([string]$url){
 $html=Page $url
 return @{Url=$url;Html=$html;Values=(Values $html);ScriptManager=[regex]::Match($html,'PageRequestManager\._initialize\([''"]([^''"]+)').Groups[1].Value}
}
function Post($client,[string]$button,[hashtable]$overrides=@{},[string]$panel='upConversation'){
 $data=@{};foreach($key in $client.Values.Keys){$data[$key]=$client.Values[$key]}
 foreach($key in $overrides.Keys){$data['ctl00$ContentPlaceHolder1$'+$key]=[string]$overrides[$key]}
 $target=if($button.StartsWith('ctl00$')){$button}else{'ctl00$ContentPlaceHolder1$'+$button}
 $data['__EVENTTARGET']=$target;$data['__EVENTARGUMENT']='';$data['__ASYNCPOST']='true';$data[$client.ScriptManager]='ctl00$ContentPlaceHolder1$'+$panel+'|'+$target
 $body=($data.GetEnumerator()|ForEach-Object{[Web.HttpUtility]::UrlEncode([string]$_.Key)+'='+[Web.HttpUtility]::UrlEncode([string]$_.Value)}) -join '&'
 $delta=$script:hostObject.Request($client.Url,$body,$true)
 if($script:hostObject.Status -ne 200 -or $delta -match '\|error\|'){[IO.File]::WriteAllText((Join-Path $output 'ajax-error.txt'),$delta);throw 'AJAX request failed; see tmp/employee-portal-results/ajax-error.txt'}
 Assert ($delta -match '\|updatePanel\|' -and $delta -notmatch '\|pageRedirect\|' -and $script:hostObject.ContentType -like 'text/plain*') 'Workspace action returns panel deltas without redirect'|Out-Host
 foreach($item in (DecodeDelta $delta)){
  if($item.Kind -eq 'hiddenField'){$client.Values[$item.ID]=$item.Value}
  if($item.Kind -eq 'updatePanel'){$values=Values $item.Value;foreach($key in $values.Keys){$client.Values[$key]=$values[$key]};$client.Html=$item.Value}
 }
 return $delta
}
$created=$false;$passed=$false
try{
 # Copy empty table shapes and defaults only. No application rows or credentials are copied.
 [void](Query $master.ConnectionString "CREATE DATABASE [$name]");$created=$true
 $sourceName=$source.InitialCatalog.Replace(']',']]')
 foreach($table in @('UsersMembers','Users_Types','Brands','Branches','Departments','JobTitles','Shift','Correspondence_Threads','Correspondence_Thread_Messages','Correspondence_Message_Attachments','Correspondence_Notifications')){
  [void](Query $test.ConnectionString "SELECT TOP(0) * INTO dbo.[$table] FROM [$sourceName].dbo.[$table]; ALTER TABLE dbo.[$table] ADD PRIMARY KEY(ID)")
  $defaults=Query $source.ConnectionString "SELECT c.name Col,d.definition Def FROM sys.default_constraints d JOIN sys.columns c ON c.object_id=d.parent_object_id AND c.column_id=d.parent_column_id WHERE d.parent_object_id=OBJECT_ID('dbo.$table')"
  foreach($value in $defaults.Rows){[void](Query $test.ConnectionString "ALTER TABLE dbo.[$table] ADD DEFAULT $($value.Def) FOR [$($value.Col)]")}
 }
 foreach($file in @('002_Page_Operations.sql','003_Module_Procedures.sql','004_Independent_Procedures.sql','005_Search_Fields.sql','006_Governance.sql','007_Catalogs.sql')){foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path 'C:/Projects/ERPProsto/ERP_Prosto/Database/Correspondence' $file)),'(?im)^\s*GO\s*$')){if($batch.Trim()){[void](Query $test.ConnectionString $batch)}}}
 [void](Query $test.ConnectionString @'
SET IDENTITY_INSERT Users_Types ON;INSERT Users_Types(ID,Title_Ar,Title_En,IsActive,IsDeleted) VALUES(1,N'مدير نظام تجريبي','Test administrator',1,0),(2,N'مدير فرع تجريبي','Test manager',1,0),(4,N'موظف تجريبي','Test employee',1,0);SET IDENTITY_INSERT Users_Types OFF;
SET IDENTITY_INSERT Brands ON;INSERT Brands(ID,Title_Ar,Title_En,IsActive,IsDeleted) VALUES(1,N'علامة تجريبية','Test brand',1,0);SET IDENTITY_INSERT Brands OFF;
SET IDENTITY_INSERT Branches ON;INSERT Branches(ID,BrandID,Title_Ar,Title_En,IsActive,IsDeleted) VALUES(1,1,N'فرع تجريبي','Test branch',1,0);SET IDENTITY_INSERT Branches OFF;
SET IDENTITY_INSERT UsersMembers ON;INSERT UsersMembers(ID,Type,FullName_Ar,Fullname_En,UserName,Brand_ID,Branch_ID,Shif_ID,IsActive,IsDeleted) VALUES(1,1,N'مدير النظام التجريبي','Test administrator','workspace-admin',1,1,1,1,0),(2,2,N'مدير الفرع التجريبي','Test manager','workspace-manager',1,1,1,1,0),(3,4,N'الموظف التجريبي','Test recipient','workspace-recipient',1,1,1,1,0),(4,2,N'مدير مستقل','Unrelated manager','workspace-outsider',1,1,1,1,0),(5,4,N'مستلم مستقل','Unrelated recipient','workspace-other',1,1,1,1,0);SET IDENTITY_INSERT UsersMembers OFF;
EXEC Insert_Correspondence_Thread @Actor=2,@Brand=0,@Recipients=N'<items><item id="3"/></items>',@Title=N'اختبار المحادثة الأولى',@Brief=N'ملخص المراسلة الأولى',@Body=N'رسالة افتتاحية أولى',@RequiresCompletion=1,@DueDate=NULL,@Files=NULL;
EXEC Insert_Correspondence_Thread @Actor=2,@Brand=0,@Recipients=N'<items><item id="3"/></items>',@Title=N'اختبار المحادثة الثانية',@Brief=N'ملخص المراسلة الثانية',@Body=N'رسالة افتتاحية ثانية',@RequiresCompletion=0,@DueDate=NULL,@Files=NULL;
EXEC Insert_Correspondence_Thread @Actor=4,@Brand=0,@Recipients=N'<items><item id="5"/></items>',@Title=N'مراسلة خاصة مستقلة',@Brief=NULL,@Body=N'محتوى سري مستقل',@RequiresCompletion=0,@DueDate=NULL,@Files=NULL;
'@)
 $threads=Query $test.ConnectionString 'SELECT ID,Title FROM Correspondence_Threads ORDER BY ID';$first=[int]$threads.Rows[0].ID;$second=[int]$threads.Rows[1].ID;$private=[int]$threads.Rows[2].ID
 [void](Query $test.ConnectionString "EXEC Insert_Correspondence_Thread_Message @Actor=3,@ThreadID=$first,@Body=N'رد الموظف في الأولى',@Files=NULL")
 [void][IO.Directory]::CreateDirectory((Join-Path $stage 'bin'));[void][IO.Directory]::CreateDirectory((Join-Path $stage 'Modules/Correspondence'));[void][IO.Directory]::CreateDirectory((Join-Path $stage 'Controls'));[void][IO.Directory]::CreateDirectory((Join-Path $stage 'FileManager/Correspondence'))
 Copy-Item -Path (Join-Path $portal 'bin/*.dll') -Destination (Join-Path $stage 'bin') -Force
 Copy-Item -Path (Join-Path $portal 'Controls/*.ascx') -Destination (Join-Path $stage 'Controls') -Force
 foreach($file in @('Site.Master','CircularNotifications.aspx','Login.aspx','Customer.Master')){Copy-Item -LiteralPath (Join-Path $portal $file) -Destination $stage}
 Copy-Item -Path (Join-Path $portal 'Modules/Correspondence/*.aspx') -Destination (Join-Path $stage 'Modules/Correspondence')
 foreach($folder in @('assets','ckeditor','fonts')){New-Item -ItemType Junction -Path (Join-Path $stage $folder) -Target (Join-Path $portal $folder)|Out-Null}
 ($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString=$test.ConnectionString
 foreach($parent in @($config.configuration.'system.web',$config.configuration.'system.webServer')){
  $element=if($parent.Name -eq 'system.web'){'httpModules'}else{'modules'};$modules=$parent.SelectSingleNode($element);if($null -eq $modules){$modules=$config.CreateElement($element);[void]$parent.AppendChild($modules)}
  $module=$config.CreateElement('add');$module.SetAttribute('name','CorrespondenceWorkspaceIdentity');$module.SetAttribute('type','CorrespondenceWorkspaceIdentity, CorrespondenceWorkspaceTests');[void]$modules.AppendChild($module)
 }
 $config.Save((Join-Path $stage 'Web.config'))
 $assembly=Join-Path $stage 'bin/CorrespondenceWorkspaceTests.dll'
 Add-Type -Path (Join-Path 'C:/Projects/ERPProsto/ERP_Prosto/Database/Correspondence' 'CorrespondenceWorkspaceTests.cs') -ReferencedAssemblies @('System.Web','System.Configuration','System.Data',(Join-Path $stage 'bin/CRM.dll')) -OutputAssembly $assembly
 $type=[Reflection.Assembly]::LoadFrom($assembly).GetType('CorrespondenceWorkspaceHost');$script:hostObject=[Web.Hosting.ApplicationHost]::CreateApplicationHost($type,'/',$stage)

 [void](Query $test.ConnectionString ("SELECT TOP(0) * INTO dbo.News FROM ["+$sourceName+"].dbo.News; ALTER TABLE dbo.News ADD PRIMARY KEY(PID);"))
 [void](Query $test.ConnectionString @'
SET IDENTITY_INSERT Brands ON;INSERT Brands(ID,Title_Ar,Title_En,IsActive,IsDeleted)VALUES(2,N'علامة مستقلة','Other brand',1,0);SET IDENTITY_INSERT Brands OFF;
SET IDENTITY_INSERT News ON;
INSERT News(PID,Brand_ID,Title_AR,Title_En,Brief_Ar,Brief_En,Details,Details_EN,Image,[Date],Item_Order,AddedUser,AddedDate,IsActive,IsDeleted)VALUES
(1,1,N'خبر اختبار البوابة','Portal news',N'ملخص عربي','English brief',N'<p>تفاصيل عربية</p>','<p>English details</p>','/FileManager/test.png',GETDATE(),1,1,GETDATE(),1,0),
(2,1,N'خبر موقوف','Paused',N'مخفي','Hidden','Hidden','Hidden',NULL,GETDATE(),2,1,GETDATE(),0,0),
(3,2,N'خبر علامة أخرى','Other brand',N'مخفي','Hidden','Hidden','Hidden',NULL,GETDATE(),3,1,GETDATE(),1,0);
SET IDENTITY_INSERT News OFF;
'@)
 foreach($batch in [regex]::Split([IO.File]::ReadAllText('C:/Projects/ERPProsto/ERP_Prosto/Database/AssessmentTraining_Retirement/002_EmployeePortal.sql'),'(?im)^\s*GO\s*$')){if($batch.Trim()){[void](Query $test.ConnectionString $batch)}}
 [void](Query $test.ConnectionString "CREATE PROCEDURE dbo.Select_Information_Pages @Actor int AS BEGIN SELECT 100 ID,N'صفحة مسموحة' Title_Ar WHERE @Actor=2;END")
 [void][IO.Directory]::CreateDirectory((Join-Path $stage 'Modules/Employees'))
 foreach($file in @('Dashboard.aspx','MyProfile.aspx','NewsDetail.aspx','HRProfile.aspx')){Copy-Item -LiteralPath (Join-Path $portal ('Modules/Employees/'+$file)) -Destination (Join-Path $stage 'Modules/Employees')}
 $html=Page '/Modules/Employees/Dashboard.aspx?workspaceActor=2'
 Assert ($script:hostObject.Status -eq 200 -and $html.Contains('مدير الفرع التجريبي') -and $html.Contains('خبر اختبار البوابة') -and -not $html.Contains('خبر علامة أخرى') -and -not $html.Contains('خبر موقوف')) 'Employee home renders its header and only active assigned-brand news'
 Assert ($html.Contains('href="/Modules/Employees/HRProfile.aspx?EmployeeID=2"') -and $html -notmatch '<div>بيانات HR</div>') 'Account profile opens HR; there is no HR main-menu entry'
 Assert ($html.Contains('Information_Pages/View.aspx?ID=100') -and $html.Contains('صفحة مسموحة') -and $html.Contains('menu-toggle')) 'Employee information navigation uses authorized titles and direct detail submenu links'
 Assert ($html -notmatch '/Modules/LMS|/Modules/Evaluations|/Modules/Checklist|طور نفسك|ادارة نظام التدريب') 'Retired assessment and learning entries are absent from the employee shell'
 [IO.File]::WriteAllText((Join-Path $output 'dashboard.html'),$html,[Text.UTF8Encoding]::new($true))
 $html=Page '/Modules/Employees/NewsDetail.aspx?workspaceActor=2&id=1'
 Assert ($script:hostObject.Status -eq 200 -and $html.Contains('English details') -and $html.Contains('data-detail-language-toggle') -and $html.Contains('data-detail-lang="en"')) 'Employee news details preserve preloaded bilingual instant-language controls'
 [void]$script:hostObject.Request('/Modules/Employees/NewsDetail.aspx?workspaceActor=2&id=3',$null,$false)
 Assert ($script:hostObject.Status -eq 404) 'Direct news access rejects another brand'
 [void]$script:hostObject.Request('/Modules/Employees/MyProfile.aspx?workspaceActor=2&EmployeeID=4',$null,$false)
 Assert ($script:hostObject.Status -eq 403) 'Another employee profile cannot be selected by URL'
 $html=Page '/Modules/Employees/HRProfile.aspx?workspaceActor=2'
 Assert ($script:hostObject.Status -eq 200 -and $html.Contains('ملف الموظف') -and $html -notmatch 'id="[^"]*btnRefresh"') 'HR displays read-only data without a refresh/update action'
 Assert ($html.Contains('hr-profile-photo') -and $html -notmatch 'user-profile-header-banner|profile-banner.png') 'Employee HR profile uses a portrait header without a cover banner'
 [IO.File]::WriteAllText((Join-Path $output 'stage.txt'),$stage);[IO.File]::WriteAllText((Join-Path $output 'database.txt'),$name)
 $passed=$true;'Employee portal focused checks passed.'
 if($KeepDatabase){"Isolated synthetic database retained for visual QA: $name"}
}finally{
 $script:hostObject=$null
 if($created -and (-not $KeepDatabase -or -not $passed) -and $name -match '^Prosto_CorrespondenceWorkspace_Test_[a-f0-9]{32}$'){[Data.SqlClient.SqlConnection]::ClearAllPools();[void](Query $master.ConnectionString "ALTER DATABASE [$name] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;DROP DATABASE [$name]")}
}
