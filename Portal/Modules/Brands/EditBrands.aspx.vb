Imports System.IO
Imports AjaxControlToolkit
Imports System.Data
Imports System.Linq

Public Class EditBrands
    Inherits PageBase

    Private LogoPath As String = Nothing

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If SessionManager.GetInstance.Users Is Nothing Then
            SystemAdministrationUI.Redirect(Me, "/login.aspx")
        End If
        If SessionManager.GetInstance.Users.UserType <> 1 Then
            SystemAdministrationUI.Redirect(Me, "/Default.aspx")
        End If

        If Not Page.IsPostBack Then
            If Request.HttpMethod="GET" Then ClearFileSession()
            FillData()
            ' تأكد أن الـ checkbox غير معطّل
            cbIsActive.Disabled = False
        End If
    End Sub

    Private Sub FillData()
        Dim ID As Integer = CInt(Request.QueryString("ID"))

        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim item = db.Select_Brands_ByID(ID).FirstOrDefault()
            If item IsNot Nothing Then
                txtFullNameAr.Text = item.Title_Ar
                txtFullNameEn.Text = item.Title_En

                ' الحقول الجديدة (تتطلب أن الإجراء المخزن يرجعها)

                ' الشعار
                hfLogoPath.Value = item.Logo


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
        Dim NameAr As String = txtFullNameAr.Text
        Dim NameEn As String = txtFullNameEn.Text
        Dim ChActive As Boolean = cbIsActive.Checked

        ' نبدأ من القيم القديمة
        LogoPath = hfLogoPath.Value

        ' لو تم رفع شعار جديد
        Dim filesAr = SaveFilesFromSession()
        If filesAr IsNot Nothing AndAlso filesAr.Count > 0 Then
            For Each f In filesAr
                LogoPath = f.Key
                Exit For
            Next
        End If



        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            ' التوقيع المفترض لـ Update_Brands_ByID بعد التعديل:
            ' Update_Brands_ByID(
            '   @ID,
            '   @Logo,
            '   @Title_Ar,
            '   @Title_En,
            '   @ModifyUser,
            '   @ModifyDate,
            '   @IsActive,
            ' )

            Using changes As New AdminRecords(Me,db)
                If Not changes.Valid(ID,NameAr,NameEn) Then Return
                db.Update_Brands_ByID(
                    ID,
                    LogoPath,
                    NameAr,
                    NameEn,
                    SessionManager.GetInstance.Users.UserID,
                    ChActive)
                changes.Record(ID,"edit")
                changes.Commit()
            End Using
        End Using

        If Not SystemAdministrationUI.Complete(Me) Then LBLPOP_ModalPopupExtender.Show()
    End Sub

    Protected Sub btnClosePopup_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Brands/ManageBrands.aspx")
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Brands/ManageBrands.aspx", True)
    End Sub

    ' الشعار
    Protected Sub TaskVideoAr_UploadComplete(sender As Object, e As AjaxFileUploadEventArgs)
        Try
            SaveFileOnSession(e.FileName, SystemAdministrationUI.UploadExtension(e.FileName,True), e.GetContents())
        Catch
        End Try
    End Sub

    Protected Sub TaskVideoAr_UploadStart(sender As Object, e As AjaxFileUploadStartEventArgs)
    End Sub





End Class
