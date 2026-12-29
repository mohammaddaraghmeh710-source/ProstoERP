Imports System.Data
Imports System.Data.SqlClient
Imports System.Web.UI.WebControls

Public Class EmployeeDashboard
    Inherits EmployeePortalHome

    Protected homeCirculars As Repeater
    Protected circularNotice As Label

    Protected litShiftName As Literal
    Protected shiftSchedule As PlaceHolder
    Protected litShiftStart As Literal
    Protected litShiftEnd As Literal
    Protected shiftNextDay As PlaceHolder
    Protected litMissingHours As Literal

    Private Sub BindAssignedShift(actor As Integer)
        Const sql As String = "SELECT s.Title_Ar, s.Start_Time, s.End_Time " &
            "FROM dbo.UsersMembers u INNER JOIN dbo.Shift s ON s.ID=u.Shif_ID " &
            "WHERE u.ID=@Actor AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 " &
            "AND s.IsActive=1 AND ISNULL(s.IsDeleted,0)=0"
        litShiftName.Text = "غير محدّدة"
        Try
            Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext(),
                  cmd As New SqlCommand(sql, DirectCast(db.Connection, SqlConnection))
                cmd.Parameters.Add("@Actor", SqlDbType.Int).Value = actor
                cmd.Connection.Open()
                Using reader = cmd.ExecuteReader(CommandBehavior.SingleRow)
                    If Not reader.Read() Then Return
                    If Not String.IsNullOrWhiteSpace(Convert.ToString(reader(0))) Then litShiftName.Text = Convert.ToString(reader(0))
                    If reader.IsDBNull(1) OrElse reader.IsDBNull(2) Then
                        litMissingHours.Text = "التوقيت غير محدّد"
                        Return
                    End If
                    Dim starts = reader.GetTimeSpan(1), ends = reader.GetTimeSpan(2)
                    litShiftStart.Text = starts.ToString("hh\:mm")
                    litShiftEnd.Text = ends.ToString("hh\:mm")
                    shiftNextDay.Visible = ends < starts
                    shiftSchedule.Visible = True
                End Using
            End Using
        Catch ex As SqlException
            System.Diagnostics.Trace.TraceError("Employee dashboard shift: SQL error {0}", ex.Number)
            litShiftName.Text = "تعذّر تحميل الوردية"
        End Try
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Dim user = SessionManager.GetInstance.Users
        If user Is Nothing OrElse user.UserType = 1 OrElse IsPostBack Then Return

        BindAssignedShift(user.UserID)
        Try
            Const limit As Integer = 3
            ' Circular_List sorts unread first. Take the newest of each group before sorting by date.
            Dim rows As DataTable = Nothing
            For Each readState As Boolean In {False, True}
                Dim data = CircularsData.Query("dbo.Circular_List",
                    CircularsData.P("@Actor", SqlDbType.Int, user.UserID),
                    CircularsData.P("@Admin", SqlDbType.Bit, False),
                    CircularsData.P("@PageSize", SqlDbType.Int, limit),
                    CircularsData.P("@ReadState", SqlDbType.Bit, readState))
                If rows Is Nothing Then
                    rows = data.Tables(2)
                    rows.PrimaryKey = {rows.Columns("ID")}
                    Dim counts = data.Tables(0).Rows(0)
                    If CInt(counts("Total")) = CInt(counts("Unread")) Then Exit For
                Else
                    rows.Merge(data.Tables(2))
                End If
            Next
            rows.DefaultView.Sort = "CircularDate DESC, ID DESC"
            Dim newest = rows.DefaultView.ToTable(False, "ID", "Title", "FileName", "CircularDate")
            While newest.Rows.Count > limit
                newest.Rows.RemoveAt(newest.Rows.Count - 1)
            End While
            homeCirculars.DataSource = newest
            homeCirculars.DataBind()
            circularNotice.Visible = newest.Rows.Count = 0
        Catch ex As SqlException
            System.Diagnostics.Trace.TraceError("Employee dashboard circulars: SQL error {0}", ex.Number)
            circularNotice.Text = "تعذّر تحميل التعاميم. حاول مرة أخرى أو افتح صفحة التعاميم."
            circularNotice.Visible = True
        End Try
    End Sub
End Class
