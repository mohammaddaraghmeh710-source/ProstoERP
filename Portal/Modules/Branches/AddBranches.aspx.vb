Imports System.IO
Imports AjaxControlToolkit
Imports System.Data
Imports System.Linq

Public Class AddBranches
    Inherits PageBase


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If SessionManager.GetInstance.Users Is Nothing Then
            SystemAdministrationUI.Redirect(Me, "/login.aspx")
        End If
        If SessionManager.GetInstance.Users.UserType <> 1 Then
            SystemAdministrationUI.Redirect(Me, "/Default.aspx")
        End If

        If Not Page.IsPostBack Then
            FillBrands()
            AdminRecords.FillBranchTypes(ddlBranchType,ddlBrand.SelectedValue)
            AdminRecords.FillRegions(ddlBrand.SelectedValue,ddlRegion)
        End If
    End Sub

    Protected Sub BrandChanged(sender As Object, e As EventArgs)
        AdminRecords.FillBranchTypes(ddlBranchType,ddlBrand.SelectedValue)
        AdminRecords.FillRegions(ddlBrand.SelectedValue,ddlRegion)
        ddlRegion.Focus()
    End Sub

    Private Sub FillBrands()
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim data = db.Select_Brands_All().Where(Function(b) b.IsActive.GetValueOrDefault() AndAlso Not b.IsDeleted.GetValueOrDefault()).OrderBy(Function(b) b.Title_Ar).ToList()

            ddlBrand.DataSource = data
            ddlBrand.DataTextField = "Title_Ar"
            ddlBrand.DataValueField = "ID"
            ddlBrand.DataBind()
        End Using

        ddlBrand.Items.Insert(0, New ListItem("-- اختر العلامة التجارية --", ""))
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        If Not Page.IsValid Then
            Return
        End If

        Dim BrandID As Integer
        If Not Integer.TryParse(ddlBrand.SelectedValue, BrandID) OrElse BrandID <= 0 Then
            AdminRecords.Warn(Me, "اختر علامة تجارية فعّالة.")
            Return
        End If
        Dim branchTypeId As Integer
        If Not Integer.TryParse(ddlBranchType.SelectedValue,branchTypeId) Then
            AdminRecords.Warn(Me,"اختر نوع الفرع.")
            Return
        End If
        Dim regionId As Integer
        If Not Integer.TryParse(ddlRegion.SelectedValue,regionId) Then
            AdminRecords.Warn(Me,"اختر المنطقة أولًا.")
            Return
        End If
        Dim NameAr As String = txtTitleAr.Text
        Dim NameEn As String = txtTitleEn.Text



        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            ' التوقيع المتوقع لـ Insert_Branches بعد التعديل:
            ' Insert_Branches(
            '   @BrandID,
            '   @Title_Ar,
            '   @Title_En,
            '   @AddedUser,
            ' )

            Using changes As New AdminRecords(Me,db)
                If Not changes.Valid(0,NameAr,NameEn,BrandID) OrElse Not changes.ValidRegion(BrandID,regionId) OrElse Not changes.ValidBranchType(branchTypeId,BrandID) Then Return
                db.Insert_Branches(
                    BrandID,
                    NameAr,
                    NameEn,
                    SessionManager.GetInstance.Users.UserID, Date.Now, Nothing, Nothing, 0, 1, 0)
                Dim savedId=changes.Added(NameAr,BrandID)
                changes.SetRegion(savedId,regionId)
                changes.SetBranchType(savedId,branchTypeId)
                changes.Commit()
            End Using
        End Using

        If Not SystemAdministrationUI.Complete(Me) Then LBLPOP_ModalPopupExtender.Show()
    End Sub

    Protected Sub btnClosePopup_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Branches/ManageBranches.aspx")
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Branches/ManageBranches.aspx", True)
    End Sub





End Class
