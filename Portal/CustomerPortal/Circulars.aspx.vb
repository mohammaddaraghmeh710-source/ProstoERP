Imports System.Data
Imports System.Web.UI.WebControls
Public Class CustomerCirculars
 Inherits CustomerPortalPage
 Protected litStats As Literal, litMessage As Literal, circularCount As Literal, circularBrandFilter As DropDownList, customerCirculars As Repeater
 Protected customerCircularReader As CircularReader
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e)
  Dim brands=CustomerPortalData.CustomerQuery("dbo.Customer_ContentBrands")
  circularBrandFilter.DataSource=brands : circularBrandFilter.DataTextField="Name_AR" : circularBrandFilter.DataValueField="BrandID" : circularBrandFilter.DataBind()
  circularBrandFilter.Items.Insert(0,New ListItem("جميع العلامات التجارية",""))
  Dim rows=CustomerPortalData.CustomerQuery("dbo.Customer_Circulars")
  customerCirculars.DataSource=rows : customerCirculars.DataBind()
  circularCount.Text=rows.Rows.Count.ToString("N0") & " تعميم"
  Dim total=rows.Rows.Count,readCount As Integer=0
  For Each row As DataRow In rows.Rows
   If CBool(row("IsRead")) Then readCount+=1
  Next
  litStats.Text="<div class='row g-4 mb-4' aria-label='إحصائيات التعاميم'>" &
   Metric("عدد التعاميم",total,"bx-broadcast","primary") &
   Metric("التعاميم المقروءة",readCount,"bx-envelope-open","success",False,True) &
   Metric("التعاميم غير المقروءة",total-readCount,"bx-envelope","warning",True) & "</div>"

  Dim id As Integer,raw=If(Request.QueryString("ID"),Request.QueryString("circular"))
  If raw IsNot Nothing Then
   If Not Integer.TryParse(raw,id) OrElse id<=0 Then Throw New System.Web.HttpException(400,"رقم التعميم غير صحيح")
   customerCircularReader.InitialID=id
  End If
 End Sub
 Private Function Metric(title As String,number As Object,icon As String,color As String,Optional unread As Boolean=False,Optional isRead As Boolean=False) As String
  Dim counter=If(unread," data-circular-unread-count='1'",If(isRead," data-circular-read-count='1'",""))
  Return "<div class='col-12 col-md-4'><div class='card type-stat-card'><div class='card-body type-flex align-items-start justify-content-between'><div><span>" & title & "</span><div class='type-stat-count'" & counter & " data-count='" & CRMData.H(number) & "' aria-live='polite'>" & CRMData.H(number) & "</div></div><span class='badge bg-label-" & color & " type-stat-icon'><i class='bx " & icon & "' aria-hidden='true'></i></span></div></div></div>"
 End Function
End Class
