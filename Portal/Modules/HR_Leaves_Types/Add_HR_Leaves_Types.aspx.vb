Imports System.Data.SqlClient
Imports System.Linq

Public Class Add_HR_Leaves_Types
    Inherits HRTypePageBase
    Protected policyEditor As HRPolicyFields

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        If Not IsPostBack Then policyEditor.Populate(False)
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        litMessage.Text = ""
        Dim coreID As Integer
        Dim maxValue As Decimal?
        If Not ReadValues(txtCoreID, txtNameAR, txtNameEn, txtMaxValue, True, litMessage, coreID, maxValue) Then Return
        Dim sortOrder As Integer
        If Not ReadOrder(txtOrder, litMessage, sortOrder) Then Return
        Try
            Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext()
                db.Connection.Open()
                Using tx = DirectCast(db.Connection, SqlConnection).BeginTransaction()
                    db.Transaction = tx
                Dim result = db.Insert_HR_Leaves_Types(coreID, txtNameAR.Text, txtNameEn.Text, maxValue, SessionManager.GetInstance.Users.UserID, chkIsActive.Checked, sortOrder).FirstOrDefault()
                If result Is Nothing Then
                    ShowMessage(litMessage, "تعذّر تأكيد إضافة العنصر.")
                    Return
                End If
                HRRequestData.SavePolicies(DirectCast(db.Connection, SqlConnection), tx, SessionManager.GetInstance.Users.UserID, "leave", result.NewID.Value, chkAllowPast.SelectedValue = "1", chkAllowInsufficient.SelectedValue = "1", policyEditor, chkIsActive.Checked)
                tx.Commit()
                End Using
            End Using
        Catch ex As ArgumentException
            ShowMessage(litMessage, ex.Message)
            Return
        Catch ex As SqlException
            ShowDatabaseError(litMessage, ex)
            Return
        End Try
        SystemAdministrationUI.Redirect(Me, "Manage_HR_Leaves_Types.aspx?added=1")
    End Sub
End Class
