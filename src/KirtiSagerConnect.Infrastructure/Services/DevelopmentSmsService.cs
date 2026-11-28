using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class DevelopmentSmsService(ILogger<DevelopmentSmsService> logger) : ISmsService
{
    public Task SendOtpAsync(string mobileNumber, string otp, OtpPurpose purpose, CancellationToken cancellationToken = default)
    {
        logger.LogWarning("Development OTP for {MobileNumber} ({Purpose}) is {Otp}", mobileNumber, purpose, otp);
        return Task.CompletedTask;
    }
}
