Imports System.Linq
Imports System.Web.UI
Imports Store = Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext

Public NotInheritable Class AdminScope
    Public Class Target
        Public Property ID As Integer
        Public Property Brand As Integer
        Public Property ParentID As Integer
        Public Property Name As String
        Public Property Caption As String
    End Class

    Private Shared Function Rows(db As Store, kind As String, brand As Integer) As List(Of Target)
        Dim fields = "b.ID,b.BrandID Brand,b.BrandID ParentID,b.Title_Ar Name,b.Title_Ar Caption"
        Dim joins = " FROM dbo.Branches b JOIN dbo.Brands a ON a.ID=b.BrandID "
        Dim active = " WHERE a.IsActive=1 AND a.IsDeleted=0 AND b.IsActive=1 AND b.IsDeleted=0 AND b.BrandID={0}"
        If kind<>"Departments" Then
            fields = "d.ID,b.BrandID Brand,b.ID ParentID,d.Title_Ar Name,CONCAT(b.Title_Ar,N' / ',d.Title_Ar) Caption"
            joins &= " JOIN dbo.Departments d ON d.BranchID=b.ID"
            active &= " AND d.IsActive=1 AND d.IsDeleted=0"
        End If
        If kind="JobTitle_Items" Then
            fields = "j.ID,b.BrandID Brand,d.ID ParentID,j.Title_Ar Name,CONCAT(b.Title_Ar,N' / ',d.Title_Ar,N' / ',j.Title_Ar) Caption"
            joins &= " JOIN dbo.JobTitles j ON j.DepartmentID=d.ID"
            active &= " AND j.IsActive=1 AND j.IsDeleted=0"
        End If
        Return db.ExecuteQuery(Of Target)("SELECT " & fields & joins & active & " ORDER BY Caption,1",brand).ToList()
    End Function

    Public Shared Sub Bind(page As Page)
        Dim moduleInfo=SystemAdministrationUI.Definition(page)
        If moduleInfo Is Nothing OrElse Not String.Equals(page.Request.Url.AbsolutePath,moduleInfo.Add,StringComparison.OrdinalIgnoreCase) Then Return
        Dim kind=moduleInfo.Manage.Split("/"c)(2)
        If Not {"Departments","JobTitles","JobTitle_Items"}.Contains(kind) Then Return
        Dim choice=TryCast(page.Master.FindControl("ContentPlaceHolder1").FindControl("ddlBrand"),WebControls.ListControl)
        Dim brand As Integer
        If choice Is Nothing OrElse Not Integer.TryParse(choice.SelectedValue,brand) Then brand=0
        Using db As New Store()
            Dim items=If(brand>0,Rows(db,kind,brand),New List(Of Target)())
            ScriptManager.RegisterStartupScript(page,page.GetType(),"scope-list","window.AdminForms && AdminForms.targets(" & SystemAdministrationUI.Json(items) & ");",True)
        End Using
    End Sub

    Public Shared Function Resolve(page As Page,db As Store,brand As Integer,source As Integer,parent As Integer) As Integer()
        Dim kind=SystemAdministrationUI.Definition(page).Manage.Split("/"c)(2)
        Dim candidates=Rows(db,kind,brand)
        Dim selected=candidates.FirstOrDefault(Function(x) x.ID=source AndAlso x.ParentID=parent)
        If selected Is Nothing Then
            AdminRecords.Warn(page,"اختر الجهة الفعالة المرتبطة بالعلامة والفرع المحددين.")
            Return Nothing
        End If
        Dim mode=page.Request.Form("adminScopeMode")
        If String.IsNullOrEmpty(mode) OrElse mode="one" Then Return {source}
        Dim allowed=candidates.Where(Function(x) String.Equals(x.Name.Trim(),selected.Name.Trim(),StringComparison.Ordinal) OrElse kind="Departments").Select(Function(x) x.ID).ToArray()
        Dim checkedIds=If(page.Request.Form("adminScopeIds"),"").Split(","c).Select(Function(x)
            Dim id As Integer
            Integer.TryParse(x,id)
            Return id
        End Function).Distinct().ToArray()
        If (mode<>"all" AndAlso mode<>"pick") OrElse checkedIds.Except(allowed).Any() OrElse (mode="all" AndAlso allowed.Except(checkedIds).Any()) Then
            AdminRecords.Warn(page,"تغيّرت الجهات المتاحة أو لم يتم تحديدها. أعد اختيار النطاق قبل الحفظ.")
            Return Nothing
        End If
        Return checkedIds
    End Function
End Class
