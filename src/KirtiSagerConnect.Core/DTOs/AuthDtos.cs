using System.ComponentModel.DataAnnotations;
using KirtiSagerConnect.Core.Entities;

namespace KirtiSagerConnect.Core.DTOs;

public class SendOtpRequest
{
    [Required(ErrorMessage = "Mobile number is required.")]
    public string MobileNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Purpose is required.")]
    public OtpPurpose Purpose { get; set; }
}

public class SendOtpResponse
{
    public Guid OtpChallengeId { get; set; }
    public int ExpiresInSeconds { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class RegisterRequest
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 200 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Block number is required.")]
    [StringLength(20, MinimumLength = 1, ErrorMessage = "Block number must be between 1 and 20 characters.")]
    public string BlockNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Flat number is required.")]
    [StringLength(20, MinimumLength = 1, ErrorMessage = "Flat number must be between 1 and 20 characters.")]
    public string FlatNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mobile number is required.")]
    public string MobileNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "OTP challenge ID is required.")]
    public Guid OtpChallengeId { get; set; }

    [Required(ErrorMessage = "OTP is required.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "OTP must be exactly 6 digits.")]
    public string Otp { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Mobile number is required.")]
    public string MobileNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "OTP challenge ID is required.")]
    public Guid OtpChallengeId { get; set; }

    [Required(ErrorMessage = "OTP is required.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "OTP must be exactly 6 digits.")]
    public string Otp { get; set; } = string.Empty;
}

public class UserProfileDto
{
    public Guid Id { get; set; }
    public string MobileNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string BlockNumber { get; set; } = string.Empty;
    public string FlatNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

public class SessionInfoDto
{
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset LastUsedAt { get; set; }
}

public class AuthResponse
{
    public UserProfileDto User { get; set; } = null!;
    public SessionInfoDto? Session { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class ErrorResponse
{
    public string Error { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public IDictionary<string, string>? Details { get; set; }
}
