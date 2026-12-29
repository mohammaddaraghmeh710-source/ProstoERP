Imports System.IO
Imports AjaxControlToolkit
Imports System.Data
Imports System.Linq

Public Class AddBrands
    Inherits PageBase

    Private Logo As String = Nothing

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If Request.HttpMethod="GET" Then ClearFileSession()
        If SessionManager.GetInstance.Users Is Nothing Then
            SystemAdministrationUI.Redirect(Me, "/login.aspx")
        End If
        If SessionManager.GetInstance.Users.UserType <> 1 Then
            SystemAdministrationUI.Redirect(Me, "/Default.aspx")
        End If
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim NameAr As String = txtFullNameAr.Text
        Dim NameEn As String = txtFullNameEn.Text

        ' 1) الشعار
        Dim filesAr = SaveFilesFromSession()
        If filesAr IsNot Nothing AndAlso filesAr.Count > 0 Then
            For Each f In filesAr
                Logo = f.Key
                Exit For
            Next
        End If



        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            ' الإجراء المعدّل:
            ' Insert_Brands(
            '   @Logo,
            '   @Title_Ar,
            '   @Title_En,
            '   @AddedUser,
            ' )

            Using changes As New AdminRecords(Me,db)
                If Not changes.Valid(0,NameAr,NameEn) Then Return
                db.Insert_Brands(
                    Logo,
                    NameAr,
                    NameEn,
                    SessionManager.GetInstance.Users.UserID)
                changes.Added(NameAr)
                changes.Commit()
            End Using
        End Using

        If Not SystemAdministrationUI.Complete(Me) Then LBLPOP_ModalPopupExtender.Show()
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





    Protected Sub btnClosePopup_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Brands/ManageBrands.aspx")
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        SystemAdministrationUI.Redirect(Me, "/Modules/Brands/ManageBrands.aspx", True)
    End Sub

End Class
