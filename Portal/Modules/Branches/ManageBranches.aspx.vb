Public Class ManageBranches
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        SystemAdministrationUI.RegisterRefresh(Me, AddressOf FillData)
        If SessionManager.GetInstance.Users Is Nothing Then
            Response.Redirect("/login.aspx")
        End If

        If SessionManager.GetInstance.Users.UserType <> 1 Then
            Response.Redirect("/Default.aspx")
        End If

        If Not Page.IsPostBack Then
            FillData()
        End If
    End Sub

    Protected Sub FillData()
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext

            Dim branches = db.Select_Branches_All().AsQueryable()
            branches = branches.OrderByDescending(Function(x) x.ID)


            Dim brands = db.Select_Brands_All().ToList()


            Dim regions = AdminRecords.BranchRegions(db)
            Dim types = db.ExecuteQuery(Of AdminRecords.RegionOption)("SELECT t.ID,t.NameAr,l.BranchID FROM dbo.BranchTypeLinks l JOIN dbo.BranchTypes t ON t.ID=l.TypeID").ToDictionary(Function(x) x.BranchID)
            Dim data =
            (From b In branches.ToList()
             Join br In brands On b.BrandID Equals br.ID
             Select New With {
                 .ID = b.ID,
                 .IsActive = b.IsActive,
                 .Title_Ar = b.Title_Ar,
                 .Title_En = b.Title_En,
                 .AddedDate = b.AddedDate,
                 .BranchTypeName = If(types.ContainsKey(b.ID),types(b.ID).NameAr,"غير محدد"),
                 .RegionName = If(regions.ContainsKey(b.ID),regions(b.ID).NameAr,"غير محددة"),
                 .BrandTitle_Ar = br.Title_Ar
             }).ToList()

            lstData.DataSource = data
            lstData.DataBind()

        End Using
    End Sub


    Private Sub lstData_ItemCommand(sender As Object, e As ListViewCommandEventArgs) Handles lstData.ItemCommand
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Try
                Select Case e.CommandName
                    Case "QRCode"
                        Dim ID As Integer = CType(e.CommandArgument, Integer)
                        Response.Redirect("/modules/QRCode/PrintQRCode.aspx?Type=branches&ID=" & ID.ToString())

                    Case "Edit"
                        Dim ID As Integer = CType(e.CommandArgument, Integer)
                        Response.Redirect("/modules/branches/EditBranches.aspx?ID=" & ID.ToString())

                    Case "DeleteItem"
                        Dim ID As Integer = CType(e.CommandArgument, Integer)
                        Using changes As New AdminRecords(Me,db)
                            If Not changes.CanDelete(ID) Then Return
                            db.Update_Branches_IsDelete_ByID(ID, True)
                            changes.Record(ID,"delete")
                            changes.Commit()
                            ScriptManager.RegisterStartupScript(Me,Me.GetType(),"deleted","SystemAdministration.notice('تم حذف السجل بنجاح.');",True)
                        End Using
                        FillData()

                End Select
            Catch ex As Exception
                AdminRecords.Warn(Me,"تعذّر إكمال الإجراء. راجع ارتباطات السجل وأعد المحاولة.")
            End Try
        End Using
    End Sub


    Protected Sub lstData_ItemDataBound(sender As Object, e As ListViewItemEventArgs) Handles lstData.ItemDataBound
        If e.Item.ItemType = ListViewItemType.DataItem Then

            'Dim lbl As Label = DirectCast(e.Item.FindControl("lblAddedDate"), Label)
            'lbl.Text = Convert.ToDateTime(lbl.Text).ToShortDateString()
        End If
    End Sub

    Protected Sub btnAddNewItem_Click(sender As Object, e As EventArgs)
        Response.Redirect("/modules/branches/AddBranches.aspx")
    End Sub

End Class
