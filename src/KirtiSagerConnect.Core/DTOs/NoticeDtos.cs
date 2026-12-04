using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using KirtiSagerConnect.Core.Entities;
namespace KirtiSagerConnect.Core.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NoticeInput(NoticeCategory Category, NoticePriority Priority,
    [Required, StringLength(120)] string Title,
    [Required, StringLength(3000)] string Description,
    bool IsPinned, DateTimeOffset? ExpiresAt, Guid ClientRequestId, Guid? ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NoticeArchiveInput(Guid ConcurrencyVersion);
public sealed class NoticeQuery
{
    [StringLength(200)] public string? Q { get; set; }
    public NoticeCategory? Category { get; set; }
    public NoticePriority? Priority { get; set; }
    public bool? IsRead { get; set; }
    [Range(1,10000)] public int Page { get; set; } = 1;
    [Range(1,50)] public int PageSize { get; set; } = 12;
}
public sealed record NoticeDto(Guid Id, NoticeCategory Category, NoticePriority Priority,
    string Title, string Description, bool IsPinned, string Status,
    DateTimeOffset PublishedAt, DateTimeOffset? ExpiresAt, DateTimeOffset UpdatedAt,
    bool IsRead, bool CanManage, Guid ConcurrencyVersion);
