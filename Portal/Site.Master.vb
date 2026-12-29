Public Class Site
    Inherits System.Web.UI.MasterPage
    Private ReadOnly db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext()

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        tmCorrespondenceCount.Enabled = True
        liNotification.Visible = True
        If Not IsPostBack Then
            If Not SessionManager.GetInstance.Users Is Nothing Then
                FillUserData()
                If tmCorrespondenceCount.Enabled Then BindCorrespondenceCount()
                If SessionManager.GetInstance.Users.UserType <> 1 Then
                    divmenu.Visible = True
                    liQuicklinks.Visible = False
                End If
            Else
                Session.Abandon()
                Session.Clear()
                Response.Redirect("~/Login.aspx")
            End If
        End If
    End Sub

    Protected Sub FillUserData()
        Try
            Dim user = SessionManager.GetInstance.Users

            If user IsNot Nothing Then
                Dim employeeId As Integer = Convert.ToInt32(user.UserID)
                lnkMyProfile.HRef = "/Modules/Employees/HRProfile.aspx?EmployeeID=" & employeeId.ToString()

                Dim UserType As String = db.Select_Users_Types_ByID(user.UserType).FirstOrDefault().Title_Ar

                ' ===================== اسم و نوع المستخدم =====================
                ' عدّل أسماء الخصائص حسب الكلاس عندك (مثلاً Name, FullName, UserTypeTitle ...)
                lblUserFullName.Text = Convert.ToString(user.NameAr)
                lblUserType.Text = UserType

                ' ===================== صورة المستخدم =====================
                Dim imgPath As String = ""
                If user.UserImage IsNot Nothing Then
                    imgPath = Convert.ToString(user.UserImage)
                End If

                If String.IsNullOrWhiteSpace(imgPath) Then
                    ' لا يوجد صورة – نحدد Avatar حسب الجنس
                    Dim gender As String = Convert.ToString(user.Gender).ToLower()

                    ' عدّل القيم حسب ما تخزنها في قاعدة البيانات (m/f أو 1/2 إلخ)
                    If gender = "f" Or gender = "female" Or gender = "2" Or gender = "أنثى" Then
                        imgPath = "/assets/img/Prosto/avatar-female.png"
                    Else
                        imgPath = "/assets/img/Prosto/avatar-male.png"
                    End If
                End If

                imgUserAvatarNavbar.ImageUrl = imgPath
                imgUserAvatarDropdown.ImageUrl = imgPath

                ' ===================== رابط "ملفي الشخصي" =====================
                ' استعمال UserID من السيشن


            End If

        Catch ex As Exception
            ' ممكن تضيف Logging هنا إذا حاب
        End Try
    End Sub

    Protected Overrides Sub OnPreRender(e As EventArgs)
        If SessionManager.GetInstance.Users IsNot Nothing Then
            Dim user=SessionManager.GetInstance.Users
            If user.UserType=1 Then
                litEmployeeInformationNavigation.Text="<li class='menu-item'><a class='menu-link' href='/Modules/Information_Pages/Manage.aspx'><i class='menu-icon tf-icons bx bx-file'></i><div>الصفحات المعلوماتية</div></a></li>"
            Else
                Try
                    Dim pages=InformationPagesData.Query("dbo.Select_Information_Pages",InformationPagesData.P("@Actor",System.Data.SqlDbType.Int,user.UserID))
                    Dim menu As New System.Text.StringBuilder("<li class='menu-item employee-information-menu'><a href='javascript:void(0)' class='menu-link menu-toggle'><i class='menu-icon tf-icons bx bx-file'></i><div>الصفحات المعلوماتية</div></a><ul class='menu-sub'>")
                    For Each row As System.Data.DataRow In pages.Rows
                        menu.Append("<li class='menu-item'><a class='menu-link' href='/Modules/Information_Pages/View.aspx?ID=").Append(CInt(row("ID"))).Append("'><div>").Append(Server.HtmlEncode(Convert.ToString(row("Title_Ar")))).Append("</div></a></li>")
                    Next
                    If pages.Rows.Count=0 Then menu.Append("<li class='menu-item'><span class='menu-link text-muted'>لا توجد صفحات متاحة</span></li>")
                    litEmployeeInformationNavigation.Text=menu.Append("</ul></li>").ToString()
                Catch ex As Exception
                    litEmployeeInformationNavigation.Text=""
                    System.Diagnostics.Trace.TraceError("Employee information navigation: {0}",ex.GetType().Name)
                End Try
            End If
        End If
        MyBase.OnPreRender(e)
    End Sub

    Protected Sub btnLogout_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnLogout.Click
        Session.Abandon()
        Session.Clear()
        Response.Redirect("~/Login.aspx")
    End Sub

    Protected Function CanUseCRM() As Boolean
        If SessionManager.GetInstance.Users Is Nothing Then Return False
        If Context.Items("CRM.Enabled") Is Nothing Then
            Try
                CRMData.Query("dbo.CRM_CheckUser", CRMData.P("@Actor_ID", System.Data.SqlDbType.Int, SessionManager.GetInstance.Users.UserID))
                Context.Items("CRM.Enabled") = True
            Catch ex As Exception
                Context.Items("CRM.Enabled") = False
            End Try
        End If
        Return CBool(Context.Items("CRM.Enabled"))
    End Function

    Protected Sub BindCorrespondenceCount()
        BindFeedbackCount()
        If SessionManager.GetInstance.Users Is Nothing Then Return
        Try
            Using data As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext()
                litCorrespondenceCount.Text = data.Select_Correspondence_UnreadCount(SessionManager.GetInstance.Users.UserID).First().UnreadThreads.ToString()
            End Using
        Catch ex As Exception
            System.Diagnostics.Trace.TraceError("Correspondence count: {0}", ex)
        End Try
    End Sub
    Protected Sub CorrespondenceCount_Tick(sender As Object, e As EventArgs)
        BindCorrespondenceCount()
    End Sub
    Protected Sub BindFeedbackCount()
        If SessionManager.GetInstance.Users Is Nothing Then Return
        Try
            litFeedbackCount.Text = SupportDeskData.Notices(SupportDeskData.Current()).Rows.Count.ToString()
            upFeedbackCount.Update()
        Catch ex As Exception
            System.Diagnostics.Trace.TraceError("Feedback count: {0}",ex)
        End Try
    End Sub
End Class
