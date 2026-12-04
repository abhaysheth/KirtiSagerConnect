namespace KirtiSagerConnect.Core.Entities;

public enum CommunityPostType { GeneralDiscussion=1, AskCommunity, RequestHelp, LostItem, FoundItem, Suggestion }
public enum CommunityStatus { Active=1, Resolved, Archived }
public enum CommunityContact { None=0, Call, WhatsApp, Both }
public enum CommunityReportReason { Harassment=1, Threats, Spam, Scam, IllegalContent, Privacy, InappropriateImage, Other }
public class CommunityPost
{
    public Guid Id {get;set;}
    public Guid AuthorUserId {get;set;}
    public User Author {get;set;}=null!;
    public CommunityPostType PostType {get;set;}
    public string Title {get;set;}="";
    public string Description {get;set;}="";
    public CommunityContact ContactPreference {get;set;}
    public CommunityStatus Status {get;set;}=CommunityStatus.Active;
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset UpdatedAt {get;set;}
    public DateTimeOffset? ResolvedAt {get;set;}
    public DateTimeOffset? ArchivedAt {get;set;}
    public Guid ConcurrencyVersion {get;set;}=Guid.NewGuid();
    public Guid ClientRequestId {get;set;}
    public string RequestHash {get;set;}="";
    public List<CommunityPostImage> Images {get;set;}=[];
    public List<CommunityComment> Comments {get;set;}=[];
    public List<CommunityPostReaction> Reactions {get;set;}=[];
}
public class CommunityPostImage
{
    public Guid Id {get;set;}
    public Guid CommunityPostId {get;set;}
    public string StorageKey {get;set;}="";
    public string ContentType {get;set;}="image/jpeg";
    public long FileSize {get;set;}
    public int DisplayOrder {get;set;}
    public DateTimeOffset CreatedAt {get;set;}
    public Guid ClientRequestId {get;set;}
    public string RequestHash {get;set;}="";
}
public class CommunityComment
{
    public Guid Id {get;set;}
    public Guid CommunityPostId {get;set;}
    public Guid AuthorUserId {get;set;}
    public User Author {get;set;}=null!;
    public Guid? ParentCommentId {get;set;}
    public string Content {get;set;}="";
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset UpdatedAt {get;set;}
    public bool IsArchived {get;set;}
    public Guid ConcurrencyVersion {get;set;}=Guid.NewGuid();
    public Guid ClientRequestId {get;set;}
    public string RequestHash {get;set;}="";
}
public class CommunityPostReaction
{
    public Guid Id {get;set;}
    public Guid CommunityPostId {get;set;}
    public Guid UserId {get;set;}
    public DateTimeOffset CreatedAt {get;set;}
}
public class CommunityContentReport
{
    public Guid Id {get;set;}
    public Guid ReporterUserId {get;set;}
    public Guid? CommunityPostId {get;set;}
    public Guid? CommunityCommentId {get;set;}
    public CommunityReportReason Reason {get;set;}
    public string? Description {get;set;}
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset? ReviewedAt {get;set;}
    public string? ResolutionNote {get;set;}
}
