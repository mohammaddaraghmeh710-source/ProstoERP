Imports System.Globalization
Imports System.Linq
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Collections.Generic
Imports System.Web.UI.WebControls
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Public Class HRData
 Inherits HRTypePageBase
 Private ReadOnly Property Actor As Integer
  Get
   Return SessionManager.GetInstance.Users.UserID
  End Get
 End Property
 Protected Overrides Sub OnInit(e As EventArgs)
  MyBase.OnInit(e)
  EmployeeHRData.AdminContext(Actor, 0)
  Response.Cache.SetNoStore()
  Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache)
 End Sub
 Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
  If Not IsPostBack Then
   Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext()
    ddlBrand.DataSource = db.Select_Brands_All().Where(Function(b) b.IsActive.GetValueOrDefault() AndAlso Not b.IsDeleted.GetValueOrDefault()).OrderBy(Function(b) b.Title_Ar).ToList()
    ddlBrand.DataValueField = "ID" : ddlBrand.DataTextField = "Title_Ar" : ddlBrand.DataBind()
   End Using
   ddlBrand.Items.Insert(0, New ListItem("اختر العلامة التجارية", "0"))
   litResults.Text = "<p class='text-muted mb-0'>اختر العلامة التجارية لعرض أنواع الإجازات والمغادرات تلقائيًا.</p>"
  End If
 End Sub
 Protected Sub BrandChanged(sender As Object, e As EventArgs)
  litMessage.Text = "" : litResults.Text = ""
  If ddlBrand.SelectedValue = "0" Then
   litResults.Text = "<p class='text-muted mb-0'>اختر العلامة التجارية لعرض أنواع الإجازات والمغادرات تلقائيًا.</p>"
   Return
  End If
  RegisterAsyncTask(New PageAsyncTask(AddressOf ReadCatalog))
 End Sub
 Private Async Function ReadCatalog() As Task
  litResults.Text = "" : litMessage.Text = ""
  Try
   Dim brand As Integer
   If Not Integer.TryParse(ddlBrand.SelectedValue, brand) OrElse brand <= 0 Then Throw New HRDisplayException("اختر العلامة التجارية.")
   Dim context = EmployeeHRData.AdminContext(Actor, brand)
   Dim api = EmployeeHRData.Api(context)
   Dim results As Tuple(Of Integer, JObject, Boolean)()
   ' Verified Bonanza type IDs; zero/all selector is rejected by the upstream service.
   Using gate As New SemaphoreSlim(3, 3)
    results = Await Task.WhenAll(Enumerable.Range(1, 19).Select(Function(id) ReadType(api, id, gate)))
   End Using
   Dim current = EmployeeHRData.AdminContext(Actor, brand)
   If context.IsNull("Version") OrElse current.IsNull("Version") OrElse Not DirectCast(context("Version"), Byte()).SequenceEqual(DirectCast(current("Version"), Byte())) Then Throw New HRDisplayException("تغيرت إعدادات الاتصال أثناء التحميل. أعد عرض البيانات.")
   Dim failed = results.Where(Function(r) r.Item3).Select(Function(r) r.Item1.ToString(CultureInfo.InvariantCulture)).ToArray()
   If failed.Length > 0 Then ShowMessage(litMessage, "تعذّر استرجاع الأنواع بالأرقام: " & String.Join("، ", failed) & ". النتائج المعروضة جزئية؛ يمكنك إعادة المحاولة.")
   Dim rows = results.Where(Function(r) r.Item2 IsNot Nothing).Select(Function(r) r.Item2).ToList()
   litResults.Text = RenderTable(rows)
  Catch ex As System.Web.HttpException
   Throw
  Catch ex As Exception
   litResults.Text = "" : ShowMessage(litMessage, EmployeeHRData.ErrorText(ex))
  End Try
 End Function
 Private Async Function ReadType(api As EmployeeHRClient, id As Integer, gate As SemaphoreSlim) As Task(Of Tuple(Of Integer, JObject, Boolean))
  Await gate.WaitAsync()
  Try
   Return Tuple.Create(id, Await api.VacationType(id), False)
  Catch ex As Exception
   Return Tuple.Create(id, DirectCast(Nothing, JObject), True)
  Finally
   gate.Release()
  End Try
 End Function
 Public Shared Function RenderTable(rows As List(Of JObject)) As String
  Dim html As New StringBuilder("<p class='text-muted small'>الأنواع المسترجعة: " & rows.Count.ToString(CultureInfo.InvariantCulture) & "</p>")
  If rows.Count = 0 Then Return html.Append("<p class='text-muted mb-0'>لم ترجع الخدمة أنواع إجازات أو مغادرات.</p>").ToString()
  Dim keys = rows.SelectMany(Function(r) r.Properties().Select(Function(p) p.Name)).Distinct(StringComparer.Ordinal).ToList()
  html.Append("<div class='table-responsive'><table class='table table-bordered table-hover hr-catalog-table mb-0'><caption class='visually-hidden'>جميع حقول أنواع الإجازات والمغادرات المسترجعة من HR</caption><thead><tr>")
  For Each key In keys
   Dim label = If(key = "VacationNo", "رقم النوع", If(key = "ArName", "الاسم بالعربية", If(key = "EnName", "الاسم بالإنجليزية", key)))
   html.Append("<th scope='col'>").Append(H(label))
   If label <> key Then html.Append("<small class='d-block text-muted' dir='ltr'>").Append(H(key)).Append("</small>")
   html.Append("</th>")
  Next
  html.Append("</tr></thead><tbody>")
  For Each row In rows
   html.Append("<tr>")
   For Each key In keys
    Dim value = row.GetValue(key, StringComparison.Ordinal)
    Dim text = If(value Is Nothing, "—", If(value.Type = JTokenType.Null, "null", If(TypeOf value Is JValue, value.ToString(), value.ToString(Formatting.None))))
    html.Append("<td data-title='").Append(H(key)).Append("'>").Append(H(text)).Append("</td>")
   Next
   html.Append("</tr>")
  Next
  Return html.Append("</tbody></table></div>").ToString()
 End Function
 Private Shared Function H(value As String) As String
  Return System.Web.HttpUtility.HtmlEncode(value)
 End Function
End Class
