using System.Net;
using System.Net.Http.Json;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.Extensions.Configuration;

namespace KirtiSagerConnect.Tests;

public class SmsDeliveryTests
{
    private sealed class RejectRequest : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new InvalidOperationException("An unconfigured gateway attempted delivery.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http://non-loopback.invalid/message")]
    public async Task UnconfiguredOrInsecureGatewayFailsWithoutSending(string? endpoint)
    {
        var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["Sms:Endpoint"] = endpoint, ["Sms:Username"] = "test", ["Sms:Password"] = Guid.NewGuid().ToString()
        }).Build();
        using var client = new HttpClient(new RejectRequest());
        var sender = new AndroidSmsService(client, settings);
        var ex = await Assert.ThrowsAsync<AppException>(() => sender.SendOtpAsync("+12025550110", "fixture", OtpPurpose.Login));
        Assert.Equal(503, ex.StatusCode);
        Assert.Equal("SMS_UNAVAILABLE", ex.ErrorCode);
    }
}
