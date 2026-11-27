using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace KirtiSagerConnect.Infrastructure.Services;

public class ConsoleSmsService : ISmsService
{
    private readonly ILogger<ConsoleSmsService> _logger;

    public ConsoleSmsService(ILogger<ConsoleSmsService> logger)
    {
        _logger = logger;
    }

    public Task SendOtpAsync(string mobileNumber, string otp, OtpPurpose purpose, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DEV SMS] Sending {Purpose} OTP {Otp} to {MobileNumber}",
            purpose,
            otp,
            mobileNumber);

        return Task.CompletedTask;
    }
}
