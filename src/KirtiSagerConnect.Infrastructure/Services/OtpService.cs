using System.Security.Cryptography;
using System.Text;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace KirtiSagerConnect.Infrastructure.Services;

public class OtpService : IOtpService
{
    private const int OtpExpiryMinutes = 5;
    private const int MaxVerificationAttempts = 3;
    private const int RateLimitMaxRequests = 5;
    private const int RateLimitWindowMinutes = 15;

    private readonly AppDbContext _db;
    private readonly ISmsService _smsService;
    private readonly byte[] _hmacKey;
    private readonly TimeProvider _timeProvider;

    public OtpService(
        AppDbContext db,
        ISmsService smsService,
        IConfiguration configuration,
        TimeProvider? timeProvider = null)
    {
        _db = db;
        _smsService = smsService;
        _timeProvider = timeProvider ?? TimeProvider.System;

        var secret = configuration["Security:OtpHmacSecret"]
                     ?? throw new InvalidOperationException("Configure Security:OtpHmacSecret.");
        if (Encoding.UTF8.GetByteCount(secret) < 32) throw new InvalidOperationException("Use a random OTP key of at least 32 bytes.");
        _hmacKey = Encoding.UTF8.GetBytes(secret);
    }

    public async Task<SendOtpResponse> CreateAndSendChallengeAsync(
        string normalizedMobile,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var windowStart = now.AddMinutes(-RateLimitWindowMinutes);

        var recentCount = await _db.OtpChallenges
            .CountAsync(
                o => o.MobileNumber == normalizedMobile && o.CreatedAt >= windowStart,
                cancellationToken);

        if (recentCount >= RateLimitMaxRequests)
        {
            throw new AppException(429, "RATE_LIMIT_EXCEEDED", "Too many OTP requests. Please try again later.");
        }

        var otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var otpHash = ComputeOtpHash(otp);

        var challenge = new OtpChallenge
        {
            Id = Guid.NewGuid(),
            MobileNumber = normalizedMobile,
            OtpHash = otpHash,
            Purpose = purpose,
            ExpiresAt = now.AddMinutes(OtpExpiryMinutes),
            Attempts = 0,
            IsConsumed = false,
            CreatedAt = now
        };

        _db.OtpChallenges.Add(challenge);
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await _smsService.SendOtpAsync(normalizedMobile, otp, purpose, cancellationToken);
        }
        catch (AppException ex) when (ex.ErrorCode == "SMS_UNAVAILABLE")
        {
            _db.OtpChallenges.Remove(challenge);
            await _db.SaveChangesAsync(cancellationToken);
            throw;
        }

        return new SendOtpResponse
        {
            OtpChallengeId = challenge.Id,
            ExpiresInSeconds = OtpExpiryMinutes * 60,
            Message = "OTP sent successfully."
        };
    }

    public async Task VerifyChallengeAsync(
        Guid challengeId,
        string normalizedMobile,
        string otp,
        OtpPurpose expectedPurpose,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = _db.Database.IsNpgsql()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        if (transaction != null)
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({challengeId.ToString()}, 0))", cancellationToken);

        var challenge = await _db.OtpChallenges
            .FirstOrDefaultAsync(o => o.Id == challengeId, cancellationToken);

        if (challenge is null
            || challenge.MobileNumber != normalizedMobile
            || challenge.Purpose != expectedPurpose)
        {
            throw new AppException(404, "CHALLENGE_NOT_FOUND", "OTP challenge not found or invalid.");
        }

        if (challenge.IsConsumed)
        {
            throw new AppException(401, "INVALID_OTP", "This OTP has already been used. Please request a new one.");
        }

        var now = _timeProvider.GetUtcNow();
        if (challenge.ExpiresAt <= now)
        {
            throw new AppException(410, "OTP_EXPIRED", "OTP has expired. Please request a new one.");
        }

        if (challenge.Attempts >= MaxVerificationAttempts)
        {
            throw new AppException(429, "MAX_ATTEMPTS_EXCEEDED", "Too many incorrect attempts. Please request a new OTP.");
        }

        challenge.Attempts += 1;

        var expectedHash = ComputeOtpHash(otp);
        var isMatch = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(challenge.OtpHash),
            Encoding.UTF8.GetBytes(expectedHash));

        if (!isMatch)
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (transaction != null) await transaction.CommitAsync(cancellationToken);
            if (challenge.Attempts >= MaxVerificationAttempts)
            {
                throw new AppException(429, "MAX_ATTEMPTS_EXCEEDED", "Too many incorrect attempts. Please request a new OTP.");
            }
            throw new AppException(401, "INVALID_OTP", "The OTP entered is incorrect.");
        }

        challenge.IsConsumed = true;
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction != null) await transaction.CommitAsync(cancellationToken);
    }

    private string ComputeOtpHash(string otp)
    {
        using var hmac = new HMACSHA256(_hmacKey);
        var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(otp));
        return Convert.ToHexString(bytes);
    }
}
