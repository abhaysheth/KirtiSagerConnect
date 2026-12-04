namespace KirtiSagerConnect.Core.Entities;

public sealed class PermissionChangeAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetUserId { get; set; }
    public Guid RoleId { get; set; }
    public string ActorIdentity { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public bool Changed { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
