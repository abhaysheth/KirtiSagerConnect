namespace KirtiSagerConnect.Core.Entities;

public enum NoticeCategory { General=1, Maintenance, WaterSupply, Electricity, Security, Festival, Emergency, Other }
public enum NoticePriority { Normal=1, Important, Urgent }
public sealed class SocietyNotice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PublisherUserId { get; set; }
    public Guid LastEditorUserId { get; set; }
    public NoticeCategory Category { get; set; }
    public NoticePriority Priority { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsPinned { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public Guid ConcurrencyVersion { get; set; } = Guid.NewGuid();
    public Guid ClientRequestId { get; set; }
    public string RequestHash { get; set; } = "";
}
public sealed class SocietyNoticeRead
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NoticeId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset ReadAt { get; set; }
}
public sealed class NoticeChangeAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NoticeId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? OldVersion { get; set; }
    public Guid NewVersion { get; set; }
}
