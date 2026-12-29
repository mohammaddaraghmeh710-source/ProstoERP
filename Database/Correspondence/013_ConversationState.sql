ALTER PROCEDURE dbo.Correspondence_Browse
 @Actor int,@All bit=0,@Person nvarchar(200)=NULL,@Title nvarchar(200)=NULL,@Filter varchar(16)='all',
 @Brand int=0,@Branch int=0,@Sender nvarchar(200)=NULL,@Receiver nvarchar(200)=NULL,
 @From datetime=NULL,@To datetime=NULL,@Kind int=0,@Priority int=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@All=0 OR Type=1))
  THROW 51400,N'غير مسموح بالاطلاع على المراسلات.',1;
 SELECT o.*,a.IsParticipant,a.IsAdmin,latest.SenderID AS LastSenderID,
 CASE WHEN @All=1 THEN o.SenderName+N' ← '+o.ReceiverName WHEN o.SenderID=@Actor THEN o.ReceiverName ELSE o.SenderName END OtherName,
 CASE WHEN o.SenderID=@Actor THEN o.ReceiverImage ELSE o.SenderImage END OtherImage,
 (SELECT COUNT(*) FROM dbo.Correspondence_Thread_Messages m WHERE m.ThreadID=o.ID AND m.ReceivedID=@Actor AND ISNULL(m.IsRead,0)=0) UnreadCount
 FROM dbo.Correspondence_Overview o JOIN dbo.Correspondence_Access(@Actor) a ON a.ID=o.ID
 OUTER APPLY (SELECT TOP (1) m.SenderID FROM dbo.Correspondence_Thread_Messages m
              WHERE m.ThreadID=o.ID ORDER BY m.ID DESC) latest
 WHERE (@All=1 OR a.IsParticipant=1)
 AND (NULLIF(@Person,'') IS NULL OR o.SenderName LIKE N'%'+@Person+N'%' OR o.ReceiverName LIKE N'%'+@Person+N'%')
 AND (NULLIF(@Title,'') IS NULL OR o.Title LIKE N'%'+@Title+N'%')
 AND (NULLIF(@Sender,'') IS NULL OR o.SenderName LIKE N'%'+@Sender+N'%')
 AND (NULLIF(@Receiver,'') IS NULL OR o.ReceiverName LIKE N'%'+@Receiver+N'%')
 AND (@Brand=0 OR o.SenderBrandID=@Brand OR o.ReceiverBrandID=@Brand)
 AND (@Branch=0 OR o.SenderBranchID=@Branch OR o.ReceiverBranchID=@Branch)
 AND (@From IS NULL OR o.CreatedDate>=@From) AND (@To IS NULL OR o.CreatedDate<@To)
 AND (@Kind=0 OR (@Kind=1 AND ISNULL(o.RequiresCompletion,0)=0) OR (@Kind=2 AND o.RequiresCompletion=1))
 AND (@Priority=0 OR o.Priority=@Priority)
 AND (@Filter='all' OR @Filter=o.State
  OR (@Filter='noReply' AND o.FirstReplyDate IS NULL AND o.CloseDate IS NULL AND o.ArchivedAt IS NULL)
  OR (@Filter='followup' AND o.InactiveParty=1 AND o.CloseDate IS NULL AND o.ArchivedAt IS NULL)
  OR (@Filter='legacy' AND o.LegacyOrganization=1)
  OR (@Filter='unread' AND EXISTS(SELECT 1 FROM dbo.Correspondence_Thread_Messages m WHERE m.ThreadID=o.ID AND m.ReceivedID=@Actor AND ISNULL(m.IsRead,0)=0)))
 OPTION(RECOMPILE, LOOP JOIN);
END;
