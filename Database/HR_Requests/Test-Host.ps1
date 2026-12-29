param([string]$BuildDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Web
$portal=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../Portal'))
$stage=Join-Path $BuildDirectory ('request-host-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory((Join-Path $stage 'bin'));[void][IO.Directory]::CreateDirectory((Join-Path $stage 'Modules/Employees/Requests'));[void][IO.Directory]::CreateDirectory((Join-Path $stage 'FileManager/HRRequests'))
[void][IO.Directory]::CreateDirectory((Join-Path $stage 'Modules/HR_Workflows'))
Copy-Item -Path (Join-Path $BuildDirectory '*.dll') -Destination (Join-Path $stage 'bin')
Copy-Item -Path (Join-Path $portal 'Modules/Employees/Requests/*.aspx') -Destination (Join-Path $stage 'Modules/Employees/Requests')
foreach($name in @('VacationReport','LeaveReport','ReportOutput','ReportFile')){Copy-Item -LiteralPath (Join-Path $portal ('Modules/HR_Workflows/'+$name+'.aspx')) -Destination (Join-Path $stage 'Modules/HR_Workflows')}
Copy-Item -LiteralPath (Join-Path $portal 'FileManager/HRRequests/web.config') -Destination (Join-Path $stage 'FileManager/HRRequests/web.config')
$cfg=[xml][IO.File]::ReadAllText((Join-Path $BuildDirectory 'RequestTests.exe.config'))
$system=$cfg.CreateElement('system.web');$system.InnerXml='<compilation targetFramework="4.8" /><httpRuntime targetFramework="4.8" /><httpModules><add name="HRFixture" type="HRRequestFixtureIdentity, RequestHost" /></httpModules><pages validateRequest="true" />';[void]$cfg.configuration.AppendChild($system)
$runtime=$cfg.CreateElement('runtime');$runtime.InnerXml='<assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1"><dependentAssembly><assemblyIdentity name="Newtonsoft.Json" publicKeyToken="30ad4fe6b2a6aeed" culture="neutral"/><bindingRedirect oldVersion="0.0.0.0-13.0.0.0" newVersion="13.0.0.0"/></dependentAssembly></assemblyBinding>';[void]$cfg.configuration.AppendChild($runtime);$cfg.Save((Join-Path $stage 'Web.config'))
[IO.File]::WriteAllText((Join-Path $stage 'Site.Master'),'<%@ Master Language="VB" %><html><head runat="server"><asp:ContentPlaceHolder ID="HeadContent" runat="server" /></head><body><form runat="server"><asp:ScriptManager ID="scripts" runat="server" /><asp:ContentPlaceHolder ID="ContentPlaceHolder1" runat="server" /></form></body></html>')
$assembly=Join-Path $stage 'bin/RequestHost.dll'
Add-Type -Path (Join-Path $PSScriptRoot 'RequestHost.cs') -ReferencedAssemblies @('System.Web','System.Configuration','System.Data',(Join-Path $stage 'bin/CRM.dll')) -OutputAssembly $assembly
$type=[Reflection.Assembly]::LoadFrom($assembly).GetType('HRRequestHost');$hostObject=[Web.Hosting.ApplicationHost]::CreateApplicationHost($type,'/',$stage)
function Assert([bool]$ok,[string]$label){if(!$ok){throw $label};"PASS HTTP: $label"}
function Page([string]$path){$html=$hostObject.Request($path,$null,$null,$null);if($hostObject.Status -ge 500){[IO.File]::WriteAllText((Join-Path $stage 'error.html'),$html);throw "Page error saved in $stage/error.html"};return $html}
function Form([object]$value,[string]$name='',[string]$bytes=''){
 $boundary='hrfixtureboundary';$json=$value|ConvertTo-Json -Compress -Depth 12
 $body="--$boundary`r`nContent-Disposition: form-data; name=`"payload`"`r`n`r`n$json`r`n"
 if($name){$body+="--$boundary`r`nContent-Disposition: form-data; name=`"files`"; filename=`"$name`"`r`nContent-Type: application/pdf`r`n`r`n$bytes`r`n"}
 $body+="--$boundary--`r`n"
 return [Text.Encoding]::UTF8.GetBytes($body)
}
$html=Page '/Modules/Employees/Requests/VacationRequest.aspx?fixtureActor=2'
Assert ($hostObject.Status -eq 200 -and $html.Contains('requestBalance') -and $html.Contains('Test applicant') -and -not $html.Contains('موظف توضيحي')) 'authenticated form renders real profile and balance field'
$boot=([regex]::Match($html,'<script id="requestBootstrap"[^>]*>(.*?)</script>','Singleline').Groups[1].Value)|ConvertFrom-Json
Assert ($boot.data.balance -eq 10 -and $boot.data.types.Count -eq 1) 'form bootstrap includes temporary ten-day balance and actual catalog'
$payload=@{kind='vacation';typeID=1;startDate=(Get-Date).AddDays(3).ToString('yyyy-MM-dd');endDate=(Get-Date).AddDays(5).ToString('yyyy-MM-dd');reason='HTTP synthetic request';submissionKey=$boot.key;alternateID=5}
$url='/Modules/Employees/Requests/Data.aspx?action=submit&fixtureActor=2'
$response=$hostObject.Request($url,(Form $payload),$null,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 403) 'missing CSRF header rejected'
$response=$hostObject.Request($url,(Form $payload 'fake.pdf' 'Not a PDF'),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 422) 'mislabeled PDF rejected'
$response=$hostObject.Request($url,(Form $payload 'synthetic.pdf' "%PDF-1.4`nSynthetic attachment"),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 200) ('multipart submission succeeds: '+$response)
$id=($response|ConvertFrom-Json).id
$response=$hostObject.Request($url,(Form $payload 'synthetic.pdf' "%PDF-1.4`nSynthetic attachment"),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 200 -and ($response|ConvertFrom-Json).id -eq $id) ('multipart replay reuses request and cleans duplicate staged file: HTTP '+$hostObject.Status+' '+$response)
$response=$hostObject.Request('/Modules/Employees/Requests/Data.aspx?action=detail&fixtureActor=2',(Form @{id=$id}),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');$detail=$response|ConvertFrom-Json
Assert ($hostObject.Status -eq 200 -and $detail.files.Count -eq 1 -and $detail.request.Duration -eq 3) 'details return persisted inclusive duration and attachment'
$fileID=$detail.files[0].ID
$file=Page ("/Modules/Employees/Requests/File.aspx?fixtureActor=2&id=$fileID");Assert ($hostObject.Status -eq 200 -and $file.StartsWith('%PDF-')) 'authorized attachment download streams staged file'
[void](Page ("/Modules/Employees/Requests/File.aspx?fixtureActor=6&id=$fileID"));Assert ($hostObject.Status -eq 404) 'unrelated employee denied attachment download'
$response=$hostObject.Request('/Modules/Employees/Requests/Data.aspx?action=detail&fixtureActor=6',(Form @{id=$id}),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 404) 'unrelated employee denied details endpoint'
$response=$hostObject.Request('/Modules/Employees/Requests/Data.aspx?action=decide&fixtureActor=7',(Form @{id=$id;version=1;decision='approved';comment='HTTP approval'}),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 200) 'authorized current HR action succeeds through endpoint'
$response=$hostObject.Request('/Modules/Employees/Requests/Data.aspx?action=decide&fixtureActor=9',(Form @{id=$id;version=1;decision='rejected';comment='Late'}),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 409) 'stale second group action returns conflict'
$html=Page '/Modules/Employees/Requests/PendingRequests.aspx?fixtureActor=7';Assert ($hostObject.Status -eq 200 -and $html.Contains('requestKind') -and $html.Contains('requestRows')) 'pending action page renders the shared table and kind filter'
$response=$hostObject.Request('/Modules/Employees/Requests/Data.aspx?action=submit&fixtureActor=0',(Form $payload),$boot.csrf,'multipart/form-data; boundary=hrfixtureboundary');Assert ($hostObject.Status -eq 401) 'unauthenticated submission rejected'
if([IO.Directory]::GetFiles((Join-Path $stage 'FileManager/HRRequests'),'*.pdf').Count -ne 1){throw 'Failed/replayed submissions left staged files.'}
'PASS HTTP: staged upload cleanup verified'
$report=Page '/Modules/HR_Workflows/VacationReport.aspx?fixtureActor=1'
Assert ($hostObject.Status -eq 200 -and $report.Contains('تصدير Excel') -and $report.Contains('تصفية التقرير') -and $report.Contains('Test applicant')) 'administrator report renders real selectors and rows'
function Attribute([string]$tag,[string]$name){$m=[regex]::Match($tag,'\b'+$name+'="([^"]*)"');return [Web.HttpUtility]::HtmlDecode($m.Groups[1].Value)}
function Fields([string]$html){
 $values=@{}
 foreach($m in [regex]::Matches($html,'<input\b[^>]*>')){$tag=$m.Value;$name=Attribute $tag 'name';$type=Attribute $tag 'type';if($name -and $type -notin @('submit','button','reset')){$values[$name]=Attribute $tag 'value'}}
 foreach($m in [regex]::Matches($html,'<select\b([^>]*)>(.*?)</select>','Singleline')){$name=Attribute $m.Groups[1].Value 'name';$items=@([regex]::Matches($m.Groups[2].Value,'<option\b[^>]*>'));$selected=@($items|Where-Object Value -match 'selected');if(!$selected.Count){$selected=@($items[0])};if($name){$values[$name]=Attribute $selected[0].Value 'value'}}
 return $values
}
$values=Fields $report;foreach($key in @($values.Keys)){if($key -like '*$status'){$values[$key]='rejected'}}
$values['__EVENTTARGET']=[regex]::Match($report,'name="([^"]*\$search)"').Groups[1].Value;$values['__EVENTARGUMENT']=''
$body=($values.GetEnumerator()|ForEach-Object{[Web.HttpUtility]::UrlEncode([string]$_.Key)+'='+[Web.HttpUtility]::UrlEncode([string]$_.Value)}) -join '&'
$report=$hostObject.Request('/Modules/HR_Workflows/VacationReport.aspx?fixtureActor=1',[Text.Encoding]::UTF8.GetBytes($body),$null,'application/x-www-form-urlencoded')
Assert ($hostObject.Status -eq 200 -and $report.Contains('option selected="selected" value="rejected"') -and $report.Contains('إجمالي النتائج: 4')) 'report filter postback retains selected state and rebinds matching rows'
$target=[regex]::Match([Web.HttpUtility]::HtmlDecode($report),"__doPostBack\('([^']+)'",'IgnoreCase').Groups[1].Value
$values=Fields $report;$values['__EVENTTARGET']=$target;$values['__EVENTARGUMENT']=''
$body=($values.GetEnumerator()|ForEach-Object{[Web.HttpUtility]::UrlEncode([string]$_.Key)+'='+[Web.HttpUtility]::UrlEncode([string]$_.Value)}) -join '&'
$report=$hostObject.Request('/Modules/HR_Workflows/VacationReport.aspx?fixtureActor=1',[Text.Encoding]::UTF8.GetBytes($body),$null,'application/x-www-form-urlencoded')
Assert ($hostObject.Status -eq 200 -and $report.Contains("<section class='card report-detail'>") -and $report.Contains('QA reason')) 'detail command renders actual approval history in read-only modal'
[void](Page '/Modules/HR_Workflows/LeaveReport.aspx?fixtureActor=1');Assert ($hostObject.Status -eq 200) 'leave report renders through shared page class'
[void](Page '/Modules/HR_Workflows/VacationReport.aspx?fixtureActor=2');Assert ($hostObject.Status -eq 403) 'employee cannot open global administrator report'
[void](Page '/Modules/HR_Workflows/ReportOutput.aspx?fixtureActor=2&kind=vacation&format=excel');Assert ($hostObject.Status -eq 403) 'employee cannot export administrator report'
[void](Page '/Modules/HR_Workflows/ReportOutput.aspx?fixtureActor=1&kind=vacation&format=excel');Assert ($hostObject.Status -eq 200 -and $hostObject.ContentType -like 'application/vnd.openxmlformats*' -and $hostObject.Bytes[0] -eq 80 -and $hostObject.Bytes[1] -eq 75) 'Excel endpoint returns a real XLSX ZIP with correct MIME'
$print=Page '/Modules/HR_Workflows/ReportOutput.aspx?fixtureActor=1&kind=vacation&format=print';Assert ($hostObject.Status -eq 200 -and $print.Contains('@media print') -and $print.Contains('الموافقات') -and $print.Contains('المرفقات')) 'print endpoint includes all filtered details'
$file=Page ("/Modules/HR_Workflows/ReportFile.aspx?fixtureActor=1&id=$fileID");Assert ($hostObject.Status -eq 200 -and $file.StartsWith('%PDF-')) 'administrator report download streams attachment without participant membership'
[void](Page ("/Modules/HR_Workflows/ReportFile.aspx?fixtureActor=2&id=$fileID"));Assert ($hostObject.Status -eq 403) 'report attachment endpoint independently rejects nonadministrator'
