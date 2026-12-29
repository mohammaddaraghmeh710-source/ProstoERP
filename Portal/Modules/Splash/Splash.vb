Imports System.Data
Imports System.Data.SqlClient
Imports System.Web
Imports System.Web.SessionState
Imports Newtonsoft.Json
Imports System.Globalization
Imports System.Linq

Public Class SplashPage
    Inherits PageBase
    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        Dim u=SessionManager.GetInstance.Users
        If u Is Nothing Then
            Response.Redirect("~/Login.aspx")
            Return
        End If
        Try
            ContentManagementData.RequireAdmin(u.UserID)
        Catch ex As HttpException When ex.GetHttpCode() = 403
            Response.Redirect("~/Modules/Employees/Dashboard.aspx")
            Return
        End Try
        Response.Cache.SetNoStore()
        If Session("SplashAdmin") Is Nothing Then Session("SplashAdmin")=Guid.NewGuid().ToString("N")
    End Sub
End Class

Public Class SplashHandler
    Implements IHttpHandler, IReadOnlySessionState
    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return False
        End Get
    End Property
    Private Shared Sub Demand(ok As Boolean, code As Integer)
        If Not ok Then Throw New HttpException(code,"Splash")
    End Sub
    Private Shared Function Ids(raw As String) As String
        Dim values=If(raw,"").Split(","c).Select(Function(x) Integer.Parse(x,CultureInfo.InvariantCulture)).Distinct().ToArray()
        Demand(values.Length>0 AndAlso values.All(Function(v) v>0),400)
        Return JsonConvert.SerializeObject(values)
    End Function
    Private Shared Function ReadTable(c As SqlConnection,sql As String) As DataTable
        Dim t As New DataTable()
        Using ad As New SqlDataAdapter(sql,c)
            ad.Fill(t)
        End Using
        Return t
    End Function
    Private Shared Function Save(c As SqlConnection,req As HttpRequest,actor As Integer,op As String) As Object
        Demand({"save","toggle","delete"}.Contains(op),400)
        Dim id=Integer.Parse(req.Form("id"))
        Using cmd As New SqlCommand("dbo.SplashSave",c)
            cmd.CommandType=CommandType.StoredProcedure
            Dim par=cmd.Parameters
            par.AddWithValue("@Actor",actor)
            par.AddWithValue("@Op",op)
            par.AddWithValue("@Id",id)
            par.AddWithValue("@Rev",Integer.Parse(req.Form("rev")))
            If op="save" Then
                For Each key In {"ar","en"}
                    Dim value=If(req.Form(key),"").Trim()
                    Demand(value.Length>0 AndAlso value.Length<=150,400)
                    par.AddWithValue("@" & key,value)
                Next
                Dim freq=req.Form("frequency")
                Demand({"login","daily","once","prelogin"}.Contains(freq),400)
                If freq<>"prelogin" Then
                    par.AddWithValue("@Brands",Ids(req.Form("Brands")))
                    Dim groups=If(req.Form("Roles"),"").Split(","c).Distinct().ToArray()
                    Demand(groups.All(Function(v) v="employee" OrElse v="customer"),400)
                    par.AddWithValue("@Roles",JsonConvert.SerializeObject(groups))
                End If
                Dim link=If(req.Form("link"),"").Trim(),dest As Uri=Nothing
                If link<>"" Then
                    Demand(link.Length<=1500 AndAlso Uri.TryCreate(link,UriKind.Absolute,dest) AndAlso
                        (dest.Scheme="http" OrElse dest.Scheme="https") AndAlso dest.Host<>"" AndAlso dest.UserInfo="",400)
                    par.AddWithValue("@Link",link)
                End If
                par.AddWithValue("@Frequency",freq)
                par.AddWithValue("@Enabled",req.Form("enabled")="1")
                If req.Form("starts")<>"" OrElse req.Form("ends")<>"" Then
                    Dim a=DateTime.ParseExact(req.Form("starts"),"yyyy-MM-ddTHH:mm",CultureInfo.InvariantCulture)
                    Dim b=DateTime.ParseExact(req.Form("ends"),"yyyy-MM-ddTHH:mm",CultureInfo.InvariantCulture)
                    Demand(a<b,400)
                    par.Add("@Starts",SqlDbType.DateTime2).Value=a
                    par.Add("@Ends",SqlDbType.DateTime2).Value=b
                End If
                Dim f=req.Files("photo")
                Demand(id<>0 OrElse f IsNot Nothing,400)
                If f IsNot Nothing Then
                    Demand(f.ContentLength>=12 AndAlso f.ContentLength<=4194304,415)
                    Try
                        Using img=System.Drawing.Image.FromStream(f.InputStream,True,True),buf As New System.IO.MemoryStream()
                            Dim jpeg=img.RawFormat.Guid=System.Drawing.Imaging.ImageFormat.Jpeg.Guid
                            Demand((jpeg OrElse img.RawFormat.Guid=System.Drawing.Imaging.ImageFormat.Png.Guid) AndAlso CLng(img.Width)*img.Height<=16000000,415)
                            img.Save(buf,If(jpeg,System.Drawing.Imaging.ImageFormat.Jpeg,System.Drawing.Imaging.ImageFormat.Png))
                            Demand(buf.Length<=4194304,415)
                            par.AddWithValue("@Mime",If(jpeg,"image/jpeg","image/png"))
                            par.Add("@Photo",SqlDbType.VarBinary,-1).Value=buf.ToArray()
                        End Using
                    Catch ex As Exception
                        Throw New HttpException(415,"image")
                    End Try
                End If
            End If
            Return cmd.ExecuteScalar()
        End Using
    End Function
    ' Cache the small rendition only. The full image is fetched for explicit previews and login.
    Private Shared Sub SendImage(c As SqlConnection,req As HttpRequest,res As HttpResponse)
        Dim id=Integer.Parse(req.QueryString("id")),rev=Integer.Parse(req.QueryString("rev"))
        Dim small=req.QueryString("thumb")="1"
        Dim key="splash.thumb." & id & "." & rev
        Dim data=If(small,TryCast(HttpRuntime.Cache(key),Byte()),Nothing)
        Dim mime="image/png"
        If data Is Nothing Then
            Using cmd As New SqlCommand("SELECT Mime,ImageBytes FROM dbo.SplashScreens WHERE ID=@id AND Rev=@rev AND Deleted=0",c)
                cmd.Parameters.AddWithValue("@id",id)
                cmd.Parameters.AddWithValue("@rev",rev)
                Using r=cmd.ExecuteReader()
                    Demand(r.Read(),404)
                    mime=CStr(r(0))
                    data=DirectCast(r(1),Byte())
                End Using
            End Using
            If small Then
                Using src As New System.IO.MemoryStream(data), img=System.Drawing.Image.FromStream(src)
                    Dim scale=Math.Min(1.0,Math.Min(480.0/img.Width,360.0/img.Height))
                    Using bmp As New System.Drawing.Bitmap(Math.Max(1,CInt(img.Width*scale)),Math.Max(1,CInt(img.Height*scale))),
                          g=System.Drawing.Graphics.FromImage(bmp), dst As New System.IO.MemoryStream()
                        g.DrawImage(img,0,0,bmp.Width,bmp.Height)
                        bmp.Save(dst,System.Drawing.Imaging.ImageFormat.Png)
                        data=dst.ToArray()
                    End Using
                End Using
                mime="image/png"
                HttpRuntime.Cache.Insert(key,data,Nothing,DateTime.UtcNow.AddMinutes(10),System.Web.Caching.Cache.NoSlidingExpiration)
            End If
        End If
        res.ContentType=mime
        res.BinaryWrite(data)
    End Sub

    Private Shared Function Items(c As SqlConnection) As DataTable
        Return ReadTable(c,"DECLARE @now datetime2=CONVERT(datetime2,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'Jordan Standard Time');
                            SELECT ID id,Rev rev,Ar ar,En en,Brands brands,Roles roles,Link link,Enabled enabled,Frequency frequency,
                            CONVERT(char(16),Starts,126) starts,CONVERT(char(16),Ends,126) ends,
                            CASE WHEN Enabled=0 THEN 'off' WHEN Starts>@now THEN 'scheduled' WHEN Ends<=@now THEN 'expired' ELSE 'active' END status
                            FROM dbo.SplashScreens WHERE Deleted=0 ORDER BY ID DESC")
    End Function
    Private Shared Sub WriteArtwork(res As HttpResponse, r As SqlDataReader)
        If Not r.Read() Then
            res.StatusCode=204
            Return
        End If
        res.ContentType=CStr(r("Mime"))
        For Each key As String In {"Ar","En","Link"}
            If Not r.IsDBNull(r.GetOrdinal(key)) Then res.Headers("X-Splash-" & key)=Uri.EscapeDataString(CStr(r(key)))
        Next
        res.BinaryWrite(DirectCast(r("ImageBytes"),Byte()))
    End Sub
    Public Sub ProcessRequest(ctx As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim req=ctx.Request,res=ctx.Response
        res.Cache.SetNoStore()
        res.ContentType="application/json"
        res.TrySkipIisCustomErrors=True
        res.Headers("X-Content-Type-Options")="nosniff"
        Try
            Dim op=req.QueryString("op")
            If op="prelogin" Then
                Demand(req.HttpMethod="GET" AndAlso req.Headers("X-Splash-Format")="image",403)
                Using publicConnection As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString),
                      publicCommand As New SqlCommand("dbo.SplashBeforeLogin",publicConnection)
                    publicConnection.Open()
                    publicCommand.CommandType=CommandType.StoredProcedure
                    Using reader=publicCommand.ExecuteReader()
                        WriteArtwork(res,reader)
                    End Using
                End Using
                Return
            End If
            Dim customer=CustomerPortalData.Current
            Dim actor As Integer
            If customer IsNot Nothing Then
                Demand(op="claim",403)
                actor=customer.AccountID
            Else
                Dim u=SessionManager.GetInstance.Users
                Demand(u IsNot Nothing,403)
                actor=u.UserID
            End If
            Dim answer As Object=Nothing
            Using c As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
                c.Open()
                If op="claim" Then
                    Dim login=TryCast(ctx.Session("SplashLogin"),String)
                    Demand(req.HttpMethod="POST" AndAlso Not String.IsNullOrEmpty(login) AndAlso req.Headers("X-Splash")=login,403)
                    Using cmd As New SqlCommand("dbo.SplashClaim",c)
                        cmd.CommandType=CommandType.StoredProcedure
                        cmd.Parameters.AddWithValue("@Actor",actor)
                        If customer IsNot Nothing Then cmd.Parameters.Add("@CustomerStamp",SqlDbType.UniqueIdentifier).Value=customer.Stamp
                        cmd.Parameters.Add("@Login",SqlDbType.Binary,32).Value=System.Text.Encoding.ASCII.GetBytes(login)
                        Using r=cmd.ExecuteReader()
                            If req.Headers("X-Splash-Format")="image" Then
                                WriteArtwork(res,r)
                                Return
                            End If
                            If r.Read() Then answer=New With {.ar=r("Ar"),.en=r("En"),.link=r("Link"),.image="data:" & CStr(r("Mime")) & ";base64," & Convert.ToBase64String(DirectCast(r("ImageBytes"),Byte()))}
                        End Using
                    End Using
                Else
                    ContentManagementData.RequireAdmin(actor)
                    If op="image" Then
                        SendImage(c,req,res)
                        Return
                    End If
                    Dim token=TryCast(ctx.Session("SplashAdmin"),String)
                    Demand(req.HttpMethod="POST" AndAlso Not String.IsNullOrEmpty(token) AndAlso token=req.Headers("X-Splash"),403)
                    If op="list" Then
                        answer=New With {
                            .brands=ReadTable(c,"SELECT ID id,Title_Ar ar,Title_En en FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar"),
                            .items=Items(c)}
                    Else
                        Save(c,req,actor,op)
                        answer=Items(c)
                    End If
                End If
            End Using
            res.Write(JsonConvert.SerializeObject(New With {.result=answer}))
        Catch ex As Exception
            Dim code=500
            If TypeOf ex Is HttpException Then code=DirectCast(ex,HttpException).GetHttpCode()
            If TypeOf ex Is FormatException OrElse TypeOf ex Is ArgumentException OrElse TypeOf ex Is OverflowException Then code=400
            If TypeOf ex Is SqlException Then
                Select Case DirectCast(ex,SqlException).Number
                    Case 51821
                        code=409
                    Case 51822
                        code=403
                    Case 51823
                        code=400
                    Case 51824
                        code=422
                End Select
            End If
            If code=500 Then Diagnostics.Trace.TraceError("Splash {0}",ex.GetType().Name)
            res.StatusCode=code
            res.Write("{}")
        End Try
    End Sub
End Class
