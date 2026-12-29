Imports System.Linq

Public Class ManageJobTitle_Items_types
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        SystemAdministrationUI.RegisterRefresh(Me, AddressOf BindData)
        If SessionManager.GetInstance.Users Is Nothing Then
            Response.Redirect("/login.aspx")
        End If
        If SessionManager.GetInstance.Users.UserType <> 1 Then
            Response.Redirect("/Default.aspx")
        End If

        If Not Page.IsPostBack Then
            BindData()
        End If
    End Sub

    Private Sub BindData()
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim data = db.Select_JobTitle_Items_Types_All().ToList()
            lstData.DataSource = data
            lstData.DataBind()
        End Using
    End Sub

    Protected Sub btnAddNewItem_Click(sender As Object, e As EventArgs)
        Response.Redirect("/Modules/JobTitle_Items_Types/AddJobTitle_Items_types.aspx")
    End Sub

    Protected Sub lstData_ItemCommand(sender As Object, e As ListViewCommandEventArgs)
        Dim id As Integer = CInt(e.CommandArgument)

        If e.CommandName = "Edit" Then
            Response.Redirect("/Modules/JobTitle_Items_Types/EditJobTitle_Items_types.aspx?ID=" & id)
            Exit Sub
        End If

        If e.CommandName = "DeleteItem" Then
            Dim userId = SessionManager.GetInstance.Users.UserID

            Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
                Using changes As New AdminRecords(Me,db)
                    If Not changes.CanDelete(ID) Then Return
                    db.Update_JobTitle_Items_Types_IsDeleted_ByID(id, True, userId)
                    changes.Record(ID,"delete")
                    changes.Commit()
                    ScriptManager.RegisterStartupScript(Me,Me.GetType(),"deleted","SystemAdministration.notice('تم حذف السجل بنجاح.');",True)
                End Using
            End Using

            BindData()
        End If
    End Sub

End Class
