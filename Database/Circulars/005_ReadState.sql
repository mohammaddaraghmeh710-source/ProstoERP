CREATE OR ALTER PROCEDURE dbo.Circular_List @Actor int,@Admin bit=0,@Search nvarchar(250)=N'',@UnreadOnly bit=0,@Page int=1,@PageSize int=20,@ReadState bit=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Admin=0 OR Type=1)) THROW 51801,'Access denied.',1;
 IF @Page<1 OR @Page>100000 OR @PageSize<1 OR @PageSize>100 THROW 51800,'Invalid paging.',1;
 DECLARE @Now datetime2(0)=SYSUTCDATETIME();
 SELECT c.ID,c.Title,c.Summary,c.Title_EN,c.Summary_EN,c.BrandID,c.HasPeriod,c.CircularDate,c.StartUtc,c.EndUtc,c.IsEnabled,c.AllowDownload,c.Audience,c.FileName,
 DATALENGTH(c.FileBytes) FileSizeBytes,c.Version,c.ModifiedUtc,
 CAST(CASE WHEN r.UserID IS NULL THEN 0 ELSE 1 END AS bit) IsRead,r.FirstReadUtc,r.LastReadUtc,
 CASE WHEN c.IsEnabled=0 THEN 'disabled' WHEN c.StartUtc>@Now THEN 'scheduled' WHEN c.EndUtc<=@Now THEN 'expired' ELSE 'active' END Status
 INTO #Items FROM dbo.Circulars c LEFT JOIN dbo.Circular_Reads r ON r.CircularID=c.ID AND r.Version=c.Version AND r.UserID=@Actor
 WHERE (@Admin=1 OR EXISTS(SELECT 1 FROM dbo.Circular_Visible(@Actor,@Now) v WHERE v.ID=c.ID))
 AND (@Search=N'' OR CHARINDEX(@Search,c.Title)>0 OR CHARINDEX(@Search,c.Summary)>0 OR CHARINDEX(@Search,c.Title_EN)>0 OR CHARINDEX(@Search,c.Summary_EN)>0);
 SELECT COUNT(*) Total,COALESCE(SUM(CASE WHEN IsRead=0 THEN 1 ELSE 0 END),0) Unread,COALESCE(SUM(CASE WHEN Status='active' THEN 1 ELSE 0 END),0) Active FROM #Items;
 SELECT COUNT(*) TotalItems FROM #Items WHERE (@UnreadOnly=0 OR IsRead=0) AND (@ReadState IS NULL OR IsRead=@ReadState);
 SELECT * FROM #Items WHERE (@UnreadOnly=0 OR IsRead=0) AND (@ReadState IS NULL OR IsRead=@ReadState) ORDER BY IsRead,CircularDate DESC,ID DESC OFFSET (@Page-1)*@PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO
