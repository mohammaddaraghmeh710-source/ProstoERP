param()
$ErrorActionPreference='Stop'
if($PSVersionTable.PSEdition -eq 'Core'){throw 'Run this System.Web test with Windows PowerShell 5.1 (powershell.exe), not pwsh.'}
Add-Type -AssemblyName System.Web
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$portal=Join-Path $root 'Portal'
$config=[xml](Get-Content -LiteralPath (Join-Path $portal 'Web.config'))
$source=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($source.DataSource -notin @('localhost','.','(local)')){throw 'Only local SQL Server is supported.'}
$name='Prosto_CorrespondenceWorkspace_Test_'+[guid]::NewGuid().ToString('N')
$master=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$master['Initial Catalog']='master'
$test=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$test['Initial Catalog']=$name
$stage=[IO.Path]::GetFullPath((Join-Path $root ('../tmp/correspondence-workspace-'+[guid]::NewGuid().ToString('N'))))
$output=[IO.Path]::GetFullPath((Join-Path $root '../tmp/correspondence-workspace-results'));[void][IO.Directory]::CreateDirectory($output)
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
 if($script:hostObject.Status -ge 500 -or $html -match 'Server Error|Parser Error|Compilation Error'){[IO.File]::WriteAllText((Join-Path $output 'error.html'),$html);throw 'Page rendering failed; see tmp/correspondence-workspace-results/error.html'}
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
 if($script:hostObject.Status -ne 200 -or $delta -match '\|error\|'){[IO.File]::WriteAllText((Join-Path $output 'ajax-error.txt'),$delta);throw 'AJAX request failed; see tmp/correspondence-workspace-results/ajax-error.txt'}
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
 foreach($file in @('002_Page_Operations.sql','003_Module_Procedures.sql','004_Independent_Procedures.sql','005_Search_Fields.sql','006_Governance.sql','007_Catalogs.sql','009_PortalFlow.sql')){foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot $file)),'(?im)^\s*GO\s*$')){if($batch.Trim()){[void](Query $test.ConnectionString $batch)}}}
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

 function Denied([string]$sql){try{[void](Query $test.ConnectionString $sql);throw 'Expected denial.'}catch [Data.SqlClient.SqlException]{if($_.Exception.Number -ne 51400){throw}}}
 Denied "EXEC Insert_Correspondence_Thread @Actor=3,@Brand=0,@Recipients=N'<items><item id=""2""/></items>',@Title=N'Forbidden',@Brief=NULL,@Body=N'No',@RequiresCompletion=0,@DueDate=NULL,@Files=NULL"
 Assert ((Query $test.ConnectionString 'SELECT * FROM dbo.Correspondence_AllowedRecipients(3,0)').Rows.Count -eq 0) 'Ordinary employee has no creation recipients and SQL denies direct creation'
 Denied "EXEC Update_Correspondence_Thread_Close @Actor=2,@ThreadID=$second,@IsCompleted=0"
 Assert (-not [bool](Query $test.ConnectionString "EXEC Correspondence_Detail @Actor=2,@ThreadID=$second").Rows[0].CanClose) 'No closure before the first recipient reply'
 Assert ([bool](Query $test.ConnectionString "EXEC Correspondence_Detail @Actor=2,@ThreadID=$first").Rows[0].CanClose) 'Recipient reply enables creator closure'
 [void](Query $test.ConnectionString "EXEC Insert_Correspondence_Thread_Message @Actor=2,@ThreadID=$first,@Body=N'Another question',@Files=NULL")
 Assert (-not [bool](Query $test.ConnectionString "EXEC Correspondence_Detail @Actor=2,@ThreadID=$first").Rows[0].CanClose) 'Creator follow-up disables closure again'
 Denied "EXEC Update_Correspondence_Thread_Close @Actor=2,@ThreadID=$first,@IsCompleted=0"
 [void](Query $test.ConnectionString "EXEC Insert_Correspondence_Thread_Message @Actor=3,@ThreadID=$first,@Body=N'Latest answer',@Files=NULL")
 Assert ([bool](Query $test.ConnectionString "EXEC Correspondence_Detail @Actor=2,@ThreadID=$first").Rows[0].CanClose) 'A new recipient response re-enables closure'
 [void](Query $test.ConnectionString "EXEC Update_Correspondence_Thread_Close @Actor=2,@ThreadID=$first,@IsCompleted=1")
 Assert ((Query $test.ConnectionString "SELECT * FROM Correspondence_Notifications WHERE ThreadID=$first AND EventType='closed'").Rows.Count -eq 2) 'Closure atomically notifies both parties'
 $message=[int](Query $test.ConnectionString "SELECT MIN(ID) ID FROM Correspondence_Thread_Messages WHERE ThreadID=$second").Rows[0].ID
 [void](Query $test.ConnectionString "EXEC Update_Correspondence_Messages_Read @Actor=3,@ThreadID=$second,@MessageIDs=N'<items><item id=""$message""/></items>';EXEC Update_Correspondence_Messages_Read @Actor=3,@ThreadID=$second,@MessageIDs=N'<items><item id=""$message""/></items>'")
 Assert ((Query $test.ConnectionString "SELECT * FROM Correspondence_Notifications WHERE EventType IN('read','reply','archived','transfer')").Rows.Count -eq 0) 'Replies and read receipts do not publish notifications'
 Assert ((Query $test.ConnectionString "SELECT * FROM Correspondence_Notifications WHERE ThreadID=$second AND EventType='created' AND UserID=3").Rows.Count -eq 1 -and (Query $test.ConnectionString "SELECT * FROM Correspondence_Notifications WHERE ThreadID=$second AND EventType='created' AND UserID=2").Rows.Count -eq 0) 'New correspondence notifies its recipient only'
 $notice=[int](Query $test.ConnectionString "SELECT TOP(1) ID FROM Correspondence_Notifications WHERE UserID=2 ORDER BY ID DESC").Rows[0].ID
 [void](Query $test.ConnectionString "EXEC Correspondence_ReadNotice @Actor=5,@NoticeID=$notice")
 Assert (-not [bool](Query $test.ConnectionString "SELECT IsRead FROM Correspondence_Notifications WHERE ID=$notice").Rows[0].IsRead) 'Another user cannot acknowledge a notice'
 [void](Query $test.ConnectionString "EXEC Correspondence_ReadNotice @Actor=2,@NoticeID=$notice")
 Assert ([bool](Query $test.ConnectionString "SELECT IsRead FROM Correspondence_Notifications WHERE ID=$notice").Rows[0].IsRead) 'Owned notice acknowledgement succeeds independently of message reads'
 # Exercise the new protected viewer through real ASP.NET, using only synthetic data.
 [void][IO.Directory]::CreateDirectory((Join-Path $stage 'bin'))
 [void][IO.Directory]::CreateDirectory((Join-Path $stage 'Modules/Correspondence'))
 [void][IO.Directory]::CreateDirectory((Join-Path $stage 'FileManager/Correspondence'))
 Copy-Item -Path (Join-Path $portal 'bin/*.dll') -Destination (Join-Path $stage 'bin') -Force
 Copy-Item -LiteralPath (Join-Path $portal 'Modules/Correspondence/DocxPreview.aspx') -Destination (Join-Path $stage 'Modules/Correspondence')
 ($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString=$test.ConnectionString
 foreach($parent in @($config.configuration.'system.web',$config.configuration.'system.webServer')){
  $element=if($parent.Name -eq 'system.web'){'httpModules'}else{'modules'};$modules=$parent.SelectSingleNode($element);if($null -eq $modules){$modules=$config.CreateElement($element);[void]$parent.AppendChild($modules)}
  $module=$config.CreateElement('add');$module.SetAttribute('name','CorrespondenceWorkspaceIdentity');$module.SetAttribute('type','CorrespondenceWorkspaceIdentity, CorrespondenceWorkspaceTests');[void]$modules.AppendChild($module)
 }
 $config.Save((Join-Path $stage 'Web.config'))
 $assembly=Join-Path $stage 'bin/CorrespondenceWorkspaceTests.dll'
 Add-Type -Path (Join-Path $PSScriptRoot 'CorrespondenceWorkspaceTests.cs') -ReferencedAssemblies @('System.Web','System.Configuration','System.Data',(Join-Path $stage 'bin/CRM.dll')) -OutputAssembly $assembly
 $type=[Reflection.Assembly]::LoadFrom($assembly).GetType('CorrespondenceWorkspaceHost');$script:hostObject=[Web.Hosting.ApplicationHost]::CreateApplicationHost($type,'/',$stage)
 Add-Type -AssemblyName System.IO.Compression
 $fileName=[guid]::NewGuid().ToString('N')+'.docx';$file=Join-Path $stage ('FileManager/Correspondence/'+$fileName)
 $stream=[IO.File]::Open($file,[IO.FileMode]::Create)
 try{
  $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$true)
  $entry=$zip.CreateEntry('word/document.xml');$writer=[IO.StreamWriter]::new($entry.Open())
  $writer.Write('<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p><w:r><w:rPr><w:b/></w:rPr><w:t>DOCX_FIXTURE &lt;script&gt;unsafe&lt;/script&gt;</w:t></w:r></w:p><w:tbl><w:tr><w:tc><w:p><w:r><w:t>TABLE_FIXTURE</w:t></w:r></w:p></w:tc></w:tr></w:tbl></w:body></w:document>');$writer.Dispose();$zip.Dispose()
 }finally{$stream.Dispose()}
 [void](Query $test.ConnectionString "INSERT Correspondence_Message_Attachments(MessageID,FileName,File_Type,FileSize,CreatedDate) VALUES($message,N'$fileName','application/vnd.openxmlformats-officedocument.wordprocessingml.document',100,GETUTCDATE())")
 $html=$script:hostObject.GetRequest('/Modules/Correspondence/DocxPreview.aspx?workspaceActor=2&file='+$fileName)
 [IO.File]::WriteAllText((Join-Path $output 'docx-result.html'),([string]$script:hostObject.Status)+[Environment]::NewLine+$html)
 Assert ($script:hostObject.Status -eq 200 -and $html.Contains('<strong>DOCX_FIXTURE &lt;script&gt;unsafe&lt;/script&gt;</strong>') -and $html.Contains('<table>') -and $html.Contains('TABLE_FIXTURE') -and -not $html.Contains('<script>unsafe')) 'DOCX owner preview preserves formatting/tables and encodes document text without external services'
 [void]$script:hostObject.GetRequest('/Modules/Correspondence/DocxPreview.aspx?workspaceActor=5&file='+$fileName)
 Assert ($script:hostObject.Status -eq 404) 'Another participant cannot preview an unrelated DOCX attachment'
 [IO.File]::WriteAllText($file,'not a Word package')
 [void]$script:hostObject.GetRequest('/Modules/Correspondence/DocxPreview.aspx?workspaceActor=2&file='+$fileName)
 Assert ($script:hostObject.Status -eq 400) 'Invalid Word packages fail safely'
 $script:hostObject=$null
 'Focused correspondence flow and DOCX checks passed.'

}finally{
 if($created -and $name -match '^Prosto_CorrespondenceWorkspace_Test_[a-f0-9]{32}$'){[Data.SqlClient.SqlConnection]::ClearAllPools();[void](Query $master.ConnectionString "ALTER DATABASE [$name] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;DROP DATABASE [$name]")}
}
