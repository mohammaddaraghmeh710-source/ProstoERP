
CREATE OR ALTER PROCEDURE dbo.Correspondence_PublishNotice @Actor int,@ThreadID int,@EventType varchar(20),@MessageID int=NULL AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51400,N'يلزم نشر الإشعار ضمن حركة المراسلة.',1;
 IF @EventType NOT IN('created','reply','read','closed','transfer','archived') THROW 51400,N'حركة إشعار غير صالحة.',1;
 IF @EventType='transfer' SET @EventType='closed';
 IF @EventType NOT IN('created','closed') RETURN;
 INSERT dbo.Correspondence_Notifications(UserID,ThreadID,MessageID,SendDate,IsRead,EventType,ActorID)
 SELECT p.UserID,t.ID,@MessageID,GETUTCDATE(),0,@EventType,@Actor FROM dbo.Correspondence_Threads t CROSS APPLY(VALUES(t.SenderID),(t.ReceiverID))p(UserID) WHERE t.ID=@ThreadID AND (@EventType='closed' OR p.UserID=t.ReceiverID);
END;

GO

CREATE OR ALTER PROCEDURE dbo.Correspondence_PortalNotices @Actor int AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'سجّل الدخول بحساب فعال.',1;
 SELECT TOP(100) t.ID,t.Title,n.ID NoticeID,n.EventType,n.SendDate,n.ActorID,u.FullName_Ar ActorName FROM dbo.Correspondence_Notifications n JOIN dbo.Correspondence_Threads t ON t.ID=n.ThreadID LEFT JOIN dbo.UsersMembers u ON u.ID=n.ActorID
 WHERE n.UserID=@Actor AND ISNULL(n.IsRead,0)=0 AND ISNULL(t.IsDeleted,0)=0 AND @Actor IN(t.SenderID,t.ReceiverID) AND (n.EventType='closed' OR (n.EventType='created' AND n.UserID=t.ReceiverID)) ORDER BY n.ID DESC;
END;

GO
