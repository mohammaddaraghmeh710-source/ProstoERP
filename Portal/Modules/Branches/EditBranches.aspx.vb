Imports System.IO
Imports AjaxControlToolkit
Imports System.Data
Imports System.Linq

Public Class EditBranches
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
            FillData()
            AdminRecords.FillBranchTypes(ddlBranchType,ddlBrand.SelectedValue,CInt(Request.QueryString("ID")))
            AdminRecords.FillRegions(ddlBrand.SelectedValue,ddlRegion,CInt(Request.QueryString("ID")))
            ' تأكد أنها مفعّلة فقط للتأكيد (عادةً هي Enabled افتراضياً)
            cbIsActive.Disabled = False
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

    Private Sub FillData()
        Dim ID As Integer = CInt(Request.QueryString("ID"))

        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim item = db.Select_Branches_ByID(ID).FirstOrDefault()
            If item IsNot Nothing Then
                ' العلامة التجارية
                If item.BrandID.HasValue Then
                    Dim brandIdStr As String = item.BrandID.Value.ToString()
                    If ddlBrand.Items.FindByValue(brandIdStr) IsNot Nothing Then
                        ddlBrand.SelectedValue = brandIdStr
                    Else
                        ddlBrand.SelectedIndex = 0
                        AdminRecords.Warn(Me, "العلامة المرتبطة بهذا الفرع غير متاحة. اختر علامة تجارية فعّالة قبل الحفظ.")
                    End If
                End If

                ' الأسماء
                txtTitleAr.Text = item.Title_Ar
                txtTitleEn.Text = item.Title_En


                ' الملفات الحالية

                ' حالة التفعيل
                cbIsActive.Checked = If(item.IsActive, True, False)
            End If
        End Using
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        If Not Page.IsValid Then
            Return
        End If

        Dim ID As Integer = CInt(Request.QueryString("ID"))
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
        Dim ChActive As Boolean = cbIsActive.Checked

        ' نبدأ من القيم القديمة المخزنة



        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            ' Update_Branches_ByID(
            '   @ID,
            '   @BrandID,
            '   @Title_Ar,
            '   @Title_En,
            '   @ModifyUser,
            '   @ModifyDate,
            '   @IsActive,
            ' )

            Using changes As New AdminRecords(Me,db)
                If Not changes.Valid(ID,NameAr,NameEn,BrandID) OrElse Not changes.ValidRegion(BrandID,regionId) OrElse Not changes.ValidBranchType(branchTypeId,BrandID) Then Return
                db.Update_Branches_ByID(
                    ID,
                    BrandID,
                    NameAr,
                    NameEn,
                    SessionManager.GetInstance.Users.UserID,
                    Date.Now,
                    ChActive)
                changes.SetRegion(ID,regionId)
                changes.SetBranchType(ID,branchTypeId)
                changes.Record(ID,"edit")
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
