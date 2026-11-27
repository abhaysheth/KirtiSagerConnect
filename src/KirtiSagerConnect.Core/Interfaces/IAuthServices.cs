using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;

namespace KirtiSagerConnect.Core.Interfaces;

public interface ISmsService
{
    Task SendOtpAsync(string mobileNumber, string otp, OtpPurpose purpose, CancellationToken cancellationToken = default);
}

public interface IOtpService
{
    Task<SendOtpResponse> CreateAndSendChallengeAsync(string normalizedMobile, OtpPurpose purpose, CancellationToken cancellationToken = default);
    Task VerifyChallengeAsync(Guid challengeId, string normalizedMobile, string otp, OtpPurpose expectedPurpose, CancellationToken cancellationToken = default);
}

public interface ISessionService
{
    Task<(string RawToken, AuthenticationSession Session)> CreateSessionAsync(Guid userId, string? deviceInfo, CancellationToken cancellationToken = default);
    Task<AuthenticationSession?> ValidateAndTouchSessionAsync(string rawToken, CancellationToken cancellationToken = default);
    Task<bool> RevokeSessionAsync(string rawToken, CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<SendOtpResponse> SendOtpAsync(SendOtpRequest request, CancellationToken cancellationToken = default);
    Task<(AuthResponse Response, string RawSessionToken, DateTimeOffset SessionExpiresAt)> RegisterAsync(RegisterRequest request, string? deviceInfo, CancellationToken cancellationToken = default);
    Task<(AuthResponse Response, string RawSessionToken, DateTimeOffset SessionExpiresAt)> LoginAsync(LoginRequest request, string? deviceInfo, CancellationToken cancellationToken = default);
    Task<AuthResponse> GetCurrentUserAsync(string rawSessionToken, CancellationToken cancellationToken = default);
    Task LogoutAsync(string rawSessionToken, CancellationToken cancellationToken = default);
}
