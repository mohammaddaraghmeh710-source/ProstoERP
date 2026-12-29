Imports System.Web.UI.WebControls
Public Class CustomerNewsList
 Inherits CustomerPortalPage
 Protected newsFeed As System.Web.UI.UserControl
 Protected brandFilter As DropDownList
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e)
  Dim brands=CustomerPortalData.CustomerQuery("dbo.Customer_ContentBrands")
  brandFilter.DataSource=brands : brandFilter.DataTextField="Name_AR" : brandFilter.DataValueField="BrandID" : brandFilter.DataBind()
  brandFilter.Items.Insert(0,New ListItem("جميع العلامات التجارية",""))
  EmployeePortalHome.BindNews(newsFeed,NewsData.CustomerItems(),True)
 End Sub
End Class
