using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Core.Utilities;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace KirtiSagerConnect.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IOtpService _otpService;
    private readonly ISessionService _sessionService;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        AppDbContext db,
        IOtpService otpService,
        ISessionService sessionService,
        TimeProvider? timeProvider = null)
    {
        _db = db;
        _otpService = otpService;
        _sessionService = sessionService;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<SendOtpResponse> SendOtpAsync(SendOtpRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedMobile = PhoneNumberNormalizer.NormalizeToE164(request.MobileNumber)
            ?? throw new AppException(400, "INVALID_MOBILE_NUMBER", "Please enter a valid mobile number.");

        var existingUser = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.MobileNumber == normalizedMobile, cancellationToken);

        if (request.Purpose == OtpPurpose.Registration)
        {
            if (existingUser is not null)
            {
                throw new AppException(
                    409,
                    "USER_ALREADY_EXISTS",
                    "An account with this mobile number already exists. Please login.");
            }
        }
        else if (request.Purpose == OtpPurpose.Login)
        {
            if (existingUser is null)
            {
                throw new AppException(
                    404,
                    "USER_NOT_FOUND",
                    "No account found with this mobile number. Please register.");
            }

            if (!existingUser.IsActive)
            {
                throw new AppException(403, "ACCOUNT_INACTIVE", "Account is not active.");
            }
        }

        return await _otpService.CreateAndSendChallengeAsync(normalizedMobile, request.Purpose, cancellationToken);
    }

    public async Task<(AuthResponse Response, string RawSessionToken, DateTimeOffset SessionExpiresAt)> RegisterAsync(
        RegisterRequest request,
        string? deviceInfo,
        CancellationToken cancellationToken = default)
    {
        var normalizedMobile = PhoneNumberNormalizer.NormalizeToE164(request.MobileNumber)
            ?? throw new AppException(400, "INVALID_MOBILE_NUMBER", "Please enter a valid mobile number.");

        await _otpService.VerifyChallengeAsync(
            request.OtpChallengeId,
            normalizedMobile,
            request.Otp,
            OtpPurpose.Registration,
            cancellationToken);

        var alreadyExists = await _db.Users
            .AnyAsync(u => u.MobileNumber == normalizedMobile, cancellationToken);

        if (alreadyExists)
        {
            throw new AppException(
                409,
                "USER_ALREADY_EXISTS",
                "An account with this mobile number already exists. Please login.");
        }

        var now = _timeProvider.GetUtcNow();
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            MobileNumber = normalizedMobile,
            IsMobileVerified = true,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        var profile = new ResidentProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FullName = request.FullName.Trim(),
            BlockNumber = request.BlockNumber.Trim(),
            FlatNumber = request.FlatNumber.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Users.Add(user);
        _db.ResidentProfiles.Add(profile);

        var residentRoleExists = await _db.Roles.AnyAsync(r => r.Id == RoleIds.Resident, cancellationToken);
        if (residentRoleExists)
        {
            _db.UserRoles.Add(new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                RoleId = RoleIds.Resident,
                AssignedAt = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        var (rawToken, session) = await _sessionService.CreateSessionAsync(userId, deviceInfo, cancellationToken);

        var response = new AuthResponse
        {
            User = new UserProfileDto
            {
                Id = user.Id,
                MobileNumber = user.MobileNumber,
                FullName = profile.FullName,
                BlockNumber = profile.BlockNumber,
                FlatNumber = profile.FlatNumber,
                IsActive = user.IsActive,
                Roles = new[] { "Resident" }
            },
            Session = new SessionInfoDto
            {
                ExpiresAt = session.ExpiresAt,
                LastUsedAt = session.LastUsedAt
            },
            Message = "Registration successful."
        };

        return (response, rawToken, session.ExpiresAt);
    }

    public async Task<(AuthResponse Response, string RawSessionToken, DateTimeOffset SessionExpiresAt)> LoginAsync(
        LoginRequest request,
        string? deviceInfo,
        CancellationToken cancellationToken = default)
    {
        var normalizedMobile = PhoneNumberNormalizer.NormalizeToE164(request.MobileNumber)
            ?? throw new AppException(400, "INVALID_MOBILE_NUMBER", "Please enter a valid mobile number.");

        await _otpService.VerifyChallengeAsync(
            request.OtpChallengeId,
            normalizedMobile,
            request.Otp,
            OtpPurpose.Login,
            cancellationToken);

        var user = await _db.Users
            .Include(u => u.ResidentProfile)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.MobileNumber == normalizedMobile, cancellationToken);

        if (user is null)
        {
            throw new AppException(
                404,
                "USER_NOT_FOUND",
                "No account found with this mobile number. Please register.");
        }

        if (!user.IsActive)
        {
            throw new AppException(403, "ACCOUNT_INACTIVE", "Account is not active.");
        }

        var (rawToken, session) = await _sessionService.CreateSessionAsync(user.Id, deviceInfo, cancellationToken);

        var response = MapToAuthResponse(user, session, "Login successful.");
        return (response, rawToken, session.ExpiresAt);
    }

    public async Task<AuthResponse> GetCurrentUserAsync(string rawSessionToken, CancellationToken cancellationToken = default)
    {
        var session = await _sessionService.ValidateAndTouchSessionAsync(rawSessionToken, cancellationToken);
        if (session is null)
        {
            throw new AppException(401, "UNAUTHORIZED", "Session invalid or expired.");
        }

        return MapToAuthResponse(session.User, session, "Authenticated.");
    }

    public async Task LogoutAsync(string rawSessionToken, CancellationToken cancellationToken = default)
    {
        var revoked = await _sessionService.RevokeSessionAsync(rawSessionToken, cancellationToken);
        if (!revoked)
        {
            throw new AppException(401, "UNAUTHORIZED", "No active session.");
        }
    }

    private static AuthResponse MapToAuthResponse(User user, AuthenticationSession session, string message)
    {
        var profile = user.ResidentProfile;
        var roles = user.UserRoles
            .Select(ur => ur.Role?.Name)
            .Where(name => !string.IsNullOrEmpty(name))
            .Cast<string>()
            .ToArray();

        return new AuthResponse
        {
            User = new UserProfileDto
            {
                Id = user.Id,
                MobileNumber = user.MobileNumber,
                FullName = profile?.FullName ?? string.Empty,
                BlockNumber = profile?.BlockNumber ?? string.Empty,
                FlatNumber = profile?.FlatNumber ?? string.Empty,
                IsActive = user.IsActive,
                Roles = roles.Length > 0 ? roles : new[] { "Resident" }
            },
            Session = new SessionInfoDto
            {
                ExpiresAt = session.ExpiresAt,
                LastUsedAt = session.LastUsedAt
            },
            Message = message
        };
    }
}
