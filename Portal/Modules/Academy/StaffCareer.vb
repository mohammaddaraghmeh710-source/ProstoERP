Imports System.Data
Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports System.Globalization
Imports Store = Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext

Public NotInheritable Class StaffCareer
    Public Shared Function FormData(page As System.Web.UI.Page, employee As Integer) As String
        ContentManagementData.RequireAdmin(SessionManager.GetInstance.Users.UserID)
        Dim setData As New DataSet
        Using db As New Store(), cn As New SqlConnection(db.Connection.ConnectionString)
            Using adapter As New SqlDataAdapter("
              SELECT ID,Title_Ar NameAr FROM dbo.Brands WHERE IsActive=1 AND IsDeleted=0 ORDER BY Title_Ar;
              SELECT ID,BrandID,Kind,ParentID,NameAr FROM dbo.AcademyStructure WHERE Active=1 AND Archived=0 AND Kind IN ('family','job','grade') ORDER BY SortOrder,NameAr;
              SELECT c.ID,c.BrandID,c.FamilyID,c.JobID,c.GradeID,CONVERT(char(10),c.Started,23) Started,
               CONVERT(char(16),c.ChangedUtc,120) Stamp,b.Title_Ar Branch,d.Title_Ar Dept,s.Title_Ar Station,j.NameAr JobName,g.NameAr GradeName,u.FullName_Ar Actor
              FROM dbo.EmployeeCareer c JOIN dbo.AcademyStructure j ON j.ID=c.JobID JOIN dbo.AcademyStructure g ON g.ID=c.GradeID
              JOIN dbo.UsersMembers u ON u.ID=c.Actor LEFT JOIN dbo.Branches b ON b.ID=c.BranchID LEFT JOIN dbo.Departments d ON d.ID=c.DepartmentID
              LEFT JOIN dbo.JobTitles s ON s.ID=c.StationID WHERE c.EmployeeID=@employee ORDER BY c.ID DESC",cn)
                adapter.SelectCommand.Parameters.AddWithValue("@employee",employee)
                adapter.Fill(setData)
            End Using
        End Using
        Dim form=page.Request.Form
        Dim serializer As New JavaScriptSerializer With {.MaxJsonLength=16000000}
        Return serializer.Serialize(New With {
            .brands=ContentManagementData.Records(setData.Tables(0)),.rows=ContentManagementData.Records(setData.Tables(1)),
            .history=ContentManagementData.Records(setData.Tables(2)),
            .today=Date.Today.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),
            .posted=New With {.BrandID=form("careerBrand"),.FamilyID=form("careerFamily"),.JobID=form("careerJob"),.GradeID=form("careerGrade"),.Started=form("careerStarted"),.ID=form("careerPrevious")}})
    End Function

    Public Shared Sub Assign(cn As SqlConnection,tx As SqlTransaction,employee As Integer,brand As Integer,family As Integer,job As Integer,grade As Integer,started As String,previous As Integer,Optional branch As Integer=0,Optional dept As Integer=0)
        Dim effective As DateTime
        If Not DateTime.TryParseExact(started,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,effective) OrElse effective.Year<1900 Then Throw New ArgumentException("أدخل تاريخ استلام الوظيفة.")
        Using cmd As New SqlCommand("dbo.AssignEmployeeCareer",cn,tx)
            cmd.CommandType=CommandType.StoredProcedure
            cmd.Parameters.AddWithValue("@Actor",CInt(SessionManager.GetInstance.Users.UserID))
            cmd.Parameters.AddWithValue("@Employee",employee)
            cmd.Parameters.AddWithValue("@Brand",brand)
            cmd.Parameters.AddWithValue("@Family",family)
            cmd.Parameters.AddWithValue("@Job",job)
            cmd.Parameters.AddWithValue("@Grade",grade)
            cmd.Parameters.Add("@Started",SqlDbType.Date).Value=effective
            cmd.Parameters.AddWithValue("@Previous",previous)
            cmd.Parameters.AddWithValue("@Batch",branch>0)
            cmd.Parameters.AddWithValue("@ExpectedBranch",branch)
            cmd.Parameters.AddWithValue("@ExpectedDepartment",dept)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Public Shared Function Save(page As System.Web.UI.Page,db As Store,employee As Integer) As Boolean
        Dim form=page.Request.Form
        Dim brand,family,job,grade,previous As Integer
        If Not Integer.TryParse(form("careerBrand"),brand) OrElse Not Integer.TryParse(form("careerFamily"),family) OrElse Not Integer.TryParse(form("careerJob"),job) OrElse Not Integer.TryParse(form("careerGrade"),grade) OrElse Not Integer.TryParse(form("careerPrevious"),previous) Then Return AdminRecords.Warn(page,"أكمل العائلة والمسمى والدرجة في البيانات الوظيفية.")
        Try
            Assign(DirectCast(db.Connection,SqlConnection),DirectCast(db.Transaction,SqlTransaction),employee,brand,family,job,grade,form("careerStarted"),previous)
            Return True
        Catch ex As SqlException When ex.Number>=52400 AndAlso ex.Number<=52409
            Return AdminRecords.Warn(page,ex.Message)
        Catch ex As ArgumentException
            Return AdminRecords.Warn(page,ex.Message)
        End Try
    End Function
End Class
