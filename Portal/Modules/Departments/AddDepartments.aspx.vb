Imports System.IO
Imports AjaxControlToolkit
Imports System.Data
Imports System.Linq

Public Class AddDepartments
    Inherits PageBase


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If SessionManager.GetInstance.Users Is Nothing Then
            SystemAdministrationUI.Redirect(Me, "/login.aspx")
        End If

        If SessionManager.GetInstance.Users.UserType <> 1 Then
            SystemAdministrationUI.Redirect(Me, "/Default.aspx")
        End If

        If Not IsPostBack Then
            FillBrands()
        End If
    End Sub

    Private Sub FillBrands()
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim data = db.Select_Brands_All() _
                     .Where(Function(x) x.IsDeleted = 0 AndAlso x.IsActive = True) _
                     .ToList()
            ddlBrand.DataSource = data
            ddlBrand.DataTextField = "Title_Ar"
            ddlBrand.DataValueField = "ID"
            ddlBrand.DataBind()
            ddlBrand.Items.Insert(0, New ListItem("اختر العلامة", ""))
        End Using
    End Sub

    Protected Sub ddlBrand_SelectedIndexChanged(sender As Object, e As EventArgs)
        Dim brandId As Integer?
        If Integer.TryParse(ddlBrand.SelectedValue, Nothing) Then
            brandId = CInt(ddlBrand.SelectedValue)
        Else
            brandId = Nothing
        End If

        FillBranches(brandId)

    End Sub

    Private Sub FillBranches(Optional brandId As Integer? = Nothing)
        ddlBranch.Items.Clear()
        ddlBranch.Items.Insert(0, New ListItem("اختر الفرع", ""))

        If Not brandId.HasValue Then Exit Sub

        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim data = db.Select_Branches_ByBrandID(brandId.Value) _
                     .Where(Function(x) x.IsDeleted = 0 AndAlso x.IsActive = True) _
                     .ToList()
            ddlBranch.DataSource = data
            ddlBranch.DataTextField = "Title_Ar"
            ddlBranch.DataValueField = "ID"
            ddlBranch.DataBind()
            ddlBranch.Items.Insert(0, New ListItem("اختر الفرع", ""))
        End Using
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        If Not Page.IsValid Then Exit Sub

        Dim branchId As Integer = 0
        Integer.TryParse(ddlBranch.SelectedValue, branchId)

        Dim nameAr As String = txtTitleAr.Text.Trim()
        Dim nameEn As String = txtTitleEn.Text.Trim()
        Dim isActive As Boolean = cbIsActive.Checked



        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            db.Connection.Open()
            Using transaction = db.Connection.BeginTransaction(System.Data.IsolationLevel.Serializable)
                db.Transaction = transaction
                Dim ids=AdminScope.Resolve(Me, db, CInt(ddlBrand.SelectedValue), branchId, CInt(ddlBrand.SelectedValue))
                If ids Is Nothing Then Return
                Using changes As New AdminRecords(Me,db)
                    For Each destination In ids
                        If Not changes.Valid(0,nameAr,nameEn,destination) Then Return
                        Dim created As Integer? = Nothing
                        db.Insert_Departments(destination,nameAr,nameEn,SessionManager.GetInstance.Users.UserID,Date.Now,Nothing,Nothing,False,isActive,created)
                        changes.Record(created.GetValueOrDefault(),"create")
                    Next
                End Using
                transaction.Commit()
            End Using
        End Using

        If Not SystemAdministrationUI.Complete(Me) Then LBLPOP_ModalPopupExtender.Show()
    End Sub




    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Departments/ManageDepartments.aspx", True)
    End Sub

    Protected Sub btnClosePopup_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Departments/ManageDepartments.aspx")
    End Sub





End Class
