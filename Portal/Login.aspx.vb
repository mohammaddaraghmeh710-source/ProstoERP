Imports System
Imports System.Linq

Public Class Login
    Inherits PageBase

    Private welcome As String

    ' Authenticate first. Only a matching campaign needs the lightweight welcome response.
    Private Sub OpenPortal(path As String, actor As Integer, Optional customer As CustomerIdentity = Nothing)
        Dim slot = Guid.NewGuid().ToString("N")
        Session.Remove("SplashLogin")
        Try
            Using cn As New System.Data.SqlClient.SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString),
                  cmd As New System.Data.SqlClient.SqlCommand("dbo.SplashClaim", cn)
                cmd.CommandType = System.Data.CommandType.StoredProcedure
                cmd.CommandTimeout = 3
                cmd.Parameters.Add("@Actor", System.Data.SqlDbType.Int).Value = actor
                cmd.Parameters.Add("@Login", System.Data.SqlDbType.Binary, 32).Value = System.Text.Encoding.ASCII.GetBytes(slot)
                If customer IsNot Nothing Then cmd.Parameters.Add("@CustomerStamp", System.Data.SqlDbType.UniqueIdentifier).Value = customer.Stamp
                cn.Open()
                Using r = cmd.ExecuteReader()
                    If r.Read() Then
                        Dim url = ResolveUrl(path)
                        Dim art = "data:" & CStr(r("Mime")) & ";base64," & Convert.ToBase64String(DirectCast(r("ImageBytes"), Byte()))
                        Dim attrs = " data-ar=""" & Server.HtmlEncode(CStr(r("Ar"))) & """ data-en=""" & Server.HtmlEncode(CStr(r("En"))) &
                            """ data-link=""" & Server.HtmlEncode(Convert.ToString(r("Link"))) & """"
                        Response.Cache.SetNoStore()
                        Response.Cache.SetCacheability(System.Web.HttpCacheability.Private)
                        welcome = "<!doctype html><html dir='rtl' lang='ar'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>" &
                            "<title>أهلًا وسهلًا</title><link rel='stylesheet' href='/Modules/Splash/splash.css?v=2'>" &
                            "<script defer src='/Modules/Splash/view.js?v=5'></script><meta http-equiv='refresh' content='12;url=" & url & "'>" &
                            "<noscript><meta http-equiv='refresh' content='0;url=" & url & "'></noscript></head>" &
                            "<body style='background:#f5f6fa'><a id='splashEntry' href='" & url & "'" & attrs & " data-image='" & art & "'>متابعة إلى الصفحة الرئيسية</a></body></html>"
                        Return
                    End If
                End Using
            End Using
        Catch ex As Exception
            System.Diagnostics.Trace.TraceWarning("Welcome unavailable: {0}", ex.GetType().Name)
            Session("SplashLogin") = slot
        End Try
        Response.Redirect(path, False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Protected Overrides Sub Render(writer As System.Web.UI.HtmlTextWriter)
        If welcome Is Nothing Then
            MyBase.Render(writer)
        Else
            writer.Write(welcome)
        End If
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If Not IsPostBack Then
            SessionManager.GetInstance.Users = Nothing
            CustomerPortalData.Current = Nothing
            Session.Remove("LogIn")
            Dim requestedKind = Request.QueryString("kind")
            If requestedKind = "customer" OrElse requestedKind = "admin" Then ddlAccountKind.SelectedValue = requestedKind
            HideAlerts()
        End If
    End Sub

    Private Sub HideAlerts()
        pnlAlert.Visible = False
        lblAlert.Text = ""
        pnlInfo.Visible = False
        lblInfo.Text = ""
    End Sub

    Private Sub ShowError(message As String)
        pnlAlert.Visible = True
        lblAlert.Text = message
        pnlInfo.Visible = False
        lblInfo.Text = ""
    End Sub

    Private Sub ShowInfo(message As String)
        pnlInfo.Visible = True
        lblInfo.Text = message
        pnlAlert.Visible = False
        lblAlert.Text = ""
    End Sub

    Private Function GetCurrentShiftId() As Integer
        Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
            Dim nowTime As TimeSpan = DateTime.Now.TimeOfDay
            Dim shifts = (From s In db.Select_Shift_All()
                          Where (s.IsDeleted = False OrElse s.IsDeleted Is Nothing) _
                            AndAlso (s.IsActive = True OrElse s.IsActive Is Nothing)
                          Select s).ToList()

            For Each s In shifts
                If Not s.Start_Time.HasValue OrElse Not s.End_Time.HasValue Then Continue For

                Dim startT As TimeSpan = s.Start_Time.Value
                Dim endT As TimeSpan = s.End_Time.Value
                Dim isMatch As Boolean

                If startT <= endT Then
                    isMatch = (nowTime >= startT AndAlso nowTime <= endT)
                Else
                    isMatch = (nowTime >= startT OrElse nowTime <= endT)
                End If

                If isMatch Then Return s.ID
            Next

            Return 0
        End Using
    End Function

    Protected Sub btnLogin_Click(sender As Object, e As EventArgs)
        Try
            HideAlerts()

            If String.IsNullOrWhiteSpace(txtUserName.Text) OrElse String.IsNullOrWhiteSpace(txtPassword.Text) Then
                ShowError("يرجى إدخال اسم المستخدم وكلمة المرور.")
                Return
            End If

            Dim accountKind = ddlAccountKind.SelectedValue
            If accountKind = "customer" Then
                Dim identity=CustomerPortalData.Login(txtUserName.Text.Trim(),txtPassword.Text)
                If identity Is Nothing Then
                    ShowError("اسم المستخدم أو كلمة المرور غير صحيحة، أو الحساب غير متاح.") : Return
                End If
                Session.Clear() : SessionManager.GetInstance.Users=Nothing : CustomerPortalData.Current=identity
                OpenPortal("~/CustomerPortal/Dashboard.aspx", identity.AccountID, identity)
                Return
            End If
            If accountKind <> "admin" AndAlso accountKind <> "employee" Then
                ShowError("اختر نوع الحساب.")
                Return
            End If
            Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext
                Dim encryptor As New Echo.Encrptor.TripleDesEncryptor()
                Dim encryptedPassword As String = encryptor.Encrypt(txtPassword.Text)
                Dim loginRow = db.Select_UsersMembers_ByUserName_Password(txtUserName.Text.Trim(), encryptedPassword).FirstOrDefault()

                If loginRow Is Nothing OrElse loginRow.ID <= 0 OrElse Not loginRow.Type.HasValue Then
                    ShowError("اسم المستخدم أو كلمة المرور غير صحيحة.")
                    Return
                End If

                If loginRow.Type.Value = 7 Then
                    ShowError("هذا الحساب غير متاح. يرجى التواصل مع مدير النظام لإنشاء حساب عميل.") : Return
                End If
                Dim isAdmin = loginRow.Type.Value = CInt(AppSettings.UserType.Admin)
                If (accountKind = "admin") <> isAdmin Then
                    ShowError("نوع الحساب المختار لا يطابق حسابك. اختر النوع الصحيح ثم حاول مجددًا.")
                    Return
                End If

                Dim user As New UserEntity With {
                    .UserID = loginRow.ID,
                    .Username = loginRow.UserName,
                    .Password = encryptedPassword,
                    .Email = loginRow.Email,
                    .PhoneNumber = loginRow.PhoneNumber,
                    .NameAr = loginRow.FullName_Ar,
                    .NameEn = loginRow.Fullname_En,
                    .UserType = loginRow.Type.Value,
                    .UserImage = loginRow.User_Image,
                    .IsDeleted = loginRow.IsDeleted,
                    .GroupID = 0
                }
                CustomerPortalData.Current=Nothing
                Session("LogIn") = loginRow.ID
                Session.Remove("SplashLogin")
                SessionManager.GetInstance.Users = user

                If SessionManager.GetInstance.Users Is Nothing OrElse SessionManager.GetInstance.Users.UserID = 0 Then
                    ShowError("تعذر تسجيل الدخول، يرجى المحاولة مرة أخرى.")
                    Return
                End If

                If isAdmin Then
                    Response.Redirect("~/Modules/Employees/Dashboard.aspx", False)
                    Context.ApplicationInstance.CompleteRequest()
                Else
                    OpenPortal("~/Modules/Employees/Dashboard.aspx", user.UserID)
                End If
                Return
            End Using
        Catch ex As Exception
            ShowError("حدث خطأ غير متوقع أثناء تسجيل الدخول. يرجى المحاولة مرة أخرى.")
        End Try
    End Sub

    Protected Sub lnkCreateAccount_Click(sender As Object, e As EventArgs)
        ShowInfo("سيتم تفعيل هذه الخدمة قريباً.")
    End Sub

End Class
