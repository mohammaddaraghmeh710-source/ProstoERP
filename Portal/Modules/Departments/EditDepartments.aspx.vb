Imports System.IO
Imports AjaxControlToolkit
Imports System.Data
Imports System.Linq

Public Class EditDepartments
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
            cbIsActive.Disabled = False
        End If
    End Sub
    Private Sub FillBrands()
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim data = db.Select_Brands_All().ToList()
            ddlBrands.DataSource = data
            ddlBrands.DataTextField = "Title_Ar"
            ddlBrands.DataValueField = "ID"
            ddlBrands.DataBind()
        End Using
        ddlBrands.Items.Insert(0, New ListItem("-- اختر العلامة التجارية --", ""))
    End Sub
    Protected Sub ddlBrands_SelectedIndexChanged(sender As Object, e As EventArgs)
        FillBranches(ddlBrands.SelectedValue)
    End Sub
    Private Sub FillBranches(Optional brandId As Integer? = Nothing)
        ddlBranch.Items.Clear()
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim data = db.Select_Branches_ByBrandID(brandId).ToList()

            ddlBranch.DataSource = data
            ddlBranch.DataTextField = "Title_Ar"
            ddlBranch.DataValueField = "ID"
            ddlBranch.DataBind()
        End Using

        ddlBranch.Items.Insert(0, New ListItem("-- اختر الفرع --", ""))
    End Sub

    Private Sub FillData()
        Dim ID As Integer = CInt(Request.QueryString("ID"))

        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim item = db.Select_Departments_ByID(ID).FirstOrDefault()
            Dim BranchData = db.Select_Branches_ByID(item.BranchID).FirstOrDefault()
            Dim BrandID = BranchData.BrandID
            FillBranches(BrandID)
            ddlBrands.SelectedValue = BrandID

            If item IsNot Nothing Then
                ' الفرع
                If item.BranchID.HasValue Then
                    Dim brId As String = item.BranchID.Value.ToString()
                    If ddlBranch.Items.FindByValue(brId) IsNot Nothing Then
                        ddlBranch.SelectedValue = brId
                    End If
                End If

                ' الأسماء
                txtTitleAr.Text = item.Title_Ar
                txtTitleEn.Text = item.Title_En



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
        Dim BranchID As Integer = CInt(ddlBranch.SelectedValue)
        Dim NameAr As String = txtTitleAr.Text
        Dim NameEn As String = txtTitleEn.Text
        Dim ChActive As Boolean = cbIsActive.Checked

        ' نبدأ من القيم القديمة



        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            ' التوقيع المفترض بعد التعديل:
            ' Update_Departments_ByID(
            '   @ID,
            '   @BranchID,
            '   @Title_Ar,
            '   @Title_En,
            '   @ModifyUser,
            '   @ModifyDate,
            '   @IsActive,
            ' )
            Using changes As New AdminRecords(Me,db)
                If Not changes.Valid(ID,NameAr,NameEn,BranchID) Then Return
                db.Update_Departments_ByID(
                    ID,
                    BranchID,
                    NameAr,
                    NameEn,
                    SessionManager.GetInstance.Users.UserID,
                    Date.Now,
                    ChActive)
                changes.Record(ID,"edit")
                changes.Commit()
            End Using
        End Using

        If Not SystemAdministrationUI.Complete(Me) Then LBLPOP_ModalPopupExtender.Show()
    End Sub

    Protected Sub btnClosePopup_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Departments/ManageDepartments.aspx")
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Departments/ManageDepartments.aspx", True)
    End Sub





End Class
