Imports System.IO
Imports System.Text.RegularExpressions
Imports System.Web
Imports System.Web.Hosting

Friend NotInheritable Class FileManagerStorage
    Friend Const News As String = "News"
    Friend Const NewsContent As String = "News/Content"
    Friend Const Guides As String = "SystemGuides"
    Friend Const Circulars As String = "Circulars"
    Friend Const Feedback As String = "EmployeeFeedback"

    Friend Shared Function CreatePath(area As String, extension As String, Optional key As String = Nothing) As String
        Dim relativePath = "FileManager/" & area & "/" & If(key, Guid.NewGuid().ToString("N")) & extension
        If Not IsPath(area, relativePath) Then Throw New ArgumentException("Invalid upload path.")
        Return relativePath
    End Function

    Friend Shared Function IsPath(area As String, relativePath As String) As Boolean
        Return relativePath IsNot Nothing AndAlso Regex.IsMatch(relativePath,
            "\AFileManager/" & Regex.Escape(area) & "/[0-9a-f]{32}\.[a-z0-9]{1,5}\z", RegexOptions.CultureInvariant)
    End Function

    Friend Shared Function PhysicalPath(area As String, relativePath As String) As String
        If Not IsPath(area, relativePath) Then Throw New HttpException(404, "الملف غير موجود.")
        Return HostingEnvironment.MapPath("~/" & relativePath)
    End Function

    Friend Shared Sub Save(area As String, relativePath As String, source As Stream, staged As List(Of String))
        Dim physical = PhysicalPath(area, relativePath)
        Directory.CreateDirectory(Path.GetDirectoryName(physical))
        Using destination As New FileStream(physical, FileMode.CreateNew, FileAccess.Write, FileShare.None)
            staged.Add(physical)
            source.CopyTo(destination)
            destination.Flush(True)
        End Using
    End Sub

    Friend Shared Sub RemoveUncommitted(paths As IEnumerable(Of String))
        For Each physical In paths
            Try
                File.Delete(physical)
            Catch ex As IOException
                Diagnostics.Trace.TraceWarning("Unable to remove an uncommitted upload.")
            Catch ex As UnauthorizedAccessException
                Diagnostics.Trace.TraceWarning("Unable to remove an uncommitted upload.")
            End Try
        Next
    End Sub
End Class
