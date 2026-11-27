namespace KirtiSagerConnect.Core.Entities;

public class User
{
    public Guid Id { get; set; }
    public string MobileNumber { get; set; } = string.Empty;
    public bool IsMobileVerified { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ResidentProfile? ResidentProfile { get; set; }
    public ICollection<AuthenticationSession> AuthenticationSessions { get; set; } = new List<AuthenticationSession>();
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
