# Local test only. The transaction is never committed.
. "$PSScriptRoot\Test-Training.ps1"
Add-Type -ReferencedAssemblies System.Web -TypeDefinition @'
using System.IO;
using System.Web;
public class AcademyTestUpload : HttpPostedFileBase {
  byte[] data;
  public AcademyTestUpload(byte[] bytes){data=bytes;}
  public override int ContentLength {get{return data.Length;}}
  public override Stream InputStream {get{return new MemoryStream(data);}}
}
'@
$cfg=[xml](Get-Content "$PSScriptRoot\..\..\Portal\Web.config" -Raw)
$c=[System.Data.SqlClient.SqlConnection]::new(($cfg.configuration.connectionStrings.add | Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($c.DataSource -ne 'localhost'){throw 'Local test only'}
$c.Open()
$tx=$c.BeginTransaction()
try{
 $q=$c.CreateCommand()
 $q.Transaction=$tx
 $q.CommandText='SELECT TOP 1 ID FROM UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0'
 $admin=[int]$q.ExecuteScalar()
 $q.CommandText='SELECT ID FROM UsersMembers WHERE Type=4 AND Employee_Number=46 AND Brand_ID=29 AND IsActive=1'
 $emp=[int]$q.ExecuteScalar()
 if(!$admin -or !$emp){throw 'Demo accounts missing'}
 $h=[CRM.TrainingHandler]::new()
 $flags=[Reflection.BindingFlags]'Instance,NonPublic'
 function Set-ValueForTest($name,$v){[CRM.TrainingHandler].GetField($name,$flags).SetValue($h,$v)}
 Set-ValueForTest db $c
 Set-ValueForTest tx $tx
 Set-ValueForTest stamp ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())
 Set-ValueForTest brand 29
 $p=[Newtonsoft.Json.Linq.JObject]::Parse($contentOriginal)
 $p['stages'][0]['evidenceRequired']=$true
 $p['stages'][0]['assessor']=[Newtonsoft.Json.Linq.JValue]::new('1')
 $path=[guid]::NewGuid()
 $id=[guid]::NewGuid()
 $q.CommandText="INSERT dbo.LearningPaths (ID,BrandID,Revision,TitleAr,TitleEn,Position,Body,Actor) VALUES(@path,29,1,N'Evidence QA','Evidence QA',1,@doc,@admin);
 INSERT dbo.LearningReleases(PathID,Revision,Body,Levels,Actor) VALUES(@path,1,@doc,@levels,@admin);
 UPDATE dbo.LearningPaths SET Published=1 WHERE ID=@path;
 UPDATE dbo.LearningEnrollments SET ClosedUtc=SYSUTCDATETIME(),ClosedBy=@admin WHERE EmployeeID=@emp AND ClosedUtc IS NULL;
 INSERT dbo.LearningEnrollments(ID,EmployeeID,BrandID,PathID,Revision,AssignedBy,Progress,Phase,AssessorType,JobID,GradeID)
 SELECT @id,u.ID,29,@path,1,@admin,@st,'pending',1,c.JobID,c.GradeID FROM dbo.UsersMembers u LEFT JOIN dbo.EmployeeCareer c ON c.EmployeeID=u.ID AND c.IsCurrent=1 AND c.BrandID=29 WHERE u.ID=@emp;"
 $st=$runType::Initial()
 $st['phase']=[Newtonsoft.Json.Linq.JValue]::new('pending')
 $st['level']=0
 foreach($pair in @{path=$path;doc=$p.ToString();levels=$levels;admin=$admin;emp=$emp;id=$id;st=$st.ToString()}.GetEnumerator()){[void]$q.Parameters.AddWithValue('@'+$pair.Key,$pair.Value)}
 [void]$q.ExecuteNonQuery()
 function Invoke-Dispatch($op,$user,$role,$body){
  Set-ValueForTest actor $user
  Set-ValueForTest role $role
  Set-ValueForTest data ([Newtonsoft.Json.Linq.JObject]::Parse(($body|ConvertTo-Json -Depth 8)))
  $res=$h.GetType().GetMethod('Dispatch',$flags).Invoke($h,@($op))
  [Newtonsoft.Json.JsonConvert]::SerializeObject($res)|ConvertFrom-Json
 }
 $form=@{id=$id.ToString();version=1;employee=$emp;marks=@($true,$true)}
 Assert-TrainingBlocked {Invoke-Dispatch evaluate $admin 1 $form}
 Set-ValueForTest proof ([AcademyTestUpload]::new([byte[]]::new(36)))
 Assert-TrainingBlocked {Invoke-Dispatch evaluate $admin 1 $form}
 $img=[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2GQAAAAASUVORK5CYII=')
 Set-ValueForTest proof ([AcademyTestUpload]::new($img))
 try{Invoke-Dispatch evaluate $emp 4 $form;throw 'Self assessment allowed'}catch{if($_.Exception.GetBaseException() -isnot [System.Web.HttpException]){throw}}
 $res=Invoke-Dispatch evaluate $admin 1 $form
 Assert-Training $res.pass 'Assessment'
 $q.CommandText='SELECT Photo FROM dbo.LearningEvidence WHERE EnrollmentID=@id AND Actor=@admin'
 Assert-Training ([Convert]::ToBase64String($q.ExecuteScalar()) -eq [Convert]::ToBase64String($img)) 'Photo storage'
 $argsProfile=@{employee=$emp;enrollment=$id.ToString()}
 $manager=Invoke-Dispatch profile $admin 1 $argsProfile
 $own=Invoke-Dispatch profile $emp 4 $argsProfile
 Assert-Training (($manager|ConvertTo-Json -Depth 20) -match '"evidence"') 'Missing proof'
 Assert-Training (($own|ConvertTo-Json -Depth 20) -notmatch '"evidence"') 'Evidence exposed'
 'PASS: required proof, signature, self-assessment rejection, photo and profile visibility'
}finally{$tx.Rollback();$c.Dispose();'Rolled back local test data'}
