namespace KirtiSagerConnect.Core.Entities;

public enum OtpPurpose
{
    Registration = 1,
    Login = 2
}

public class OtpChallenge
{
    public Guid Id { get; set; }
    public string MobileNumber { get; set; } = string.Empty;
    public string OtpHash { get; set; } = string.Empty;
    public OtpPurpose Purpose { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool IsConsumed { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
