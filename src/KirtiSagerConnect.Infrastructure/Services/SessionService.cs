using System.Security.Cryptography;
using System.Text;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KirtiSagerConnect.Infrastructure.Services;

public class SessionService : ISessionService
{
    public const int SessionDurationDays = 30;
    private const int SlidingRenewalThresholdDays = 15;

    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;

    public SessionService(AppDbContext db, TimeProvider? timeProvider = null)
    {
        _db = db;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<(string RawToken, AuthenticationSession Session)> CreateSessionAsync(
        Guid userId,
        string? deviceInfo,
        CancellationToken cancellationToken = default)
    {
        var rawBytes = RandomNumberGenerator.GetBytes(32);
        var rawToken = Convert.ToBase64String(rawBytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        var tokenHash = ComputeTokenHash(rawToken);
        var now = _timeProvider.GetUtcNow();

        var session = new AuthenticationSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RefreshTokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now.AddDays(SessionDurationDays),
            LastUsedAt = now,
            RevokedAt = null,
            DeviceInfo = deviceInfo?.Length > 500 ? deviceInfo[..500] : deviceInfo
        };

        _db.AuthenticationSessions.Add(session);
        await _db.SaveChangesAsync(cancellationToken);

        return (rawToken, session);
    }

    public async Task<AuthenticationSession?> ValidateAndTouchSessionAsync(
        string rawToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return null;

        var tokenHash = ComputeTokenHash(rawToken);
        var now = _timeProvider.GetUtcNow();

        var session = await _db.AuthenticationSessions
            .Include(s => s.User)
                .ThenInclude(u => u.ResidentProfile)
            .Include(s => s.User)
                .ThenInclude(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == tokenHash, cancellationToken);

        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= now)
            return null;

        if (!session.User.IsActive)
            return null;

        session.LastUsedAt = now;
        if (session.ExpiresAt - now < TimeSpan.FromDays(SlidingRenewalThresholdDays))
        {
            session.ExpiresAt = now.AddDays(SessionDurationDays);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return session;
    }

    public async Task<bool> RevokeSessionAsync(string rawToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return false;

        var tokenHash = ComputeTokenHash(rawToken);
        var session = await _db.AuthenticationSessions
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == tokenHash, cancellationToken);

        if (session is null || session.RevokedAt is not null)
            return false;

        session.RevokedAt = _timeProvider.GetUtcNow();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string ComputeTokenHash(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes);
    }
}
