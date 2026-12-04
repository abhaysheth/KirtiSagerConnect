using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using KirtiSagerConnect.Core.Entities;
namespace KirtiSagerConnect.Core.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CommunityPostInput(CommunityPostType PostType,[Required,MaxLength(120)] string Title,
    [Required,MaxLength(3000)] string Description,CommunityContact ContactPreference,Guid ClientRequestId,Guid? ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CommunityStatusInput(CommunityStatus Status,Guid ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CommunityCommentInput([Required,MaxLength(1000)] string Content,Guid? ParentCommentId,Guid ClientRequestId);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CommunityCommentEdit([Required,MaxLength(1000)] string Content,Guid ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CommunityImageOrder(Guid[] ImageIds,Guid ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CommunityReportInput(CommunityReportReason Reason,[MaxLength(1000)] string? Description);
public record CommunityReportReceipt(Guid Id,string Message);
public record CommunityLikeDto(int LikeCount,bool LikedByMe);
public record CommunityImageDto(Guid Id,int DisplayOrder,string Url);
public record CommunityPostDto(Guid Id,CommunityPostType PostType,string Title,string Description,
    CommunityContact ContactPreference,string? ContactNumber,CommunityStatus Status,string AuthorName,
    bool IsOwner,DateTimeOffset CreatedAt,DateTimeOffset UpdatedAt,DateTimeOffset? ResolvedAt,
    DateTimeOffset? ArchivedAt,Guid ConcurrencyVersion,int LikeCount,bool LikedByMe,int CommentCount,
    IReadOnlyList<CommunityImageDto> Images);
public record CommunityCommentDto(Guid Id,Guid? ParentCommentId,string? Content,string? AuthorName,bool IsOwner,
    bool IsArchived,DateTimeOffset CreatedAt,DateTimeOffset UpdatedAt,Guid ConcurrencyVersion,int ReplyCount);
public record CommunityPage<T>(IReadOnlyList<T> Items,int Total,int Page,int PageSize);
public class CommunityQuery
{
    [MaxLength(120)] public string? Q {get;set;}
    public string Filter {get;set;}="all";
    public CommunityPostType? PostType {get;set;}
    public CommunityStatus? Status {get;set;}
    [Range(1,10000)] public int Page {get;set;}=1;
    [Range(1,50)] public int PageSize {get;set;}=12;
}
