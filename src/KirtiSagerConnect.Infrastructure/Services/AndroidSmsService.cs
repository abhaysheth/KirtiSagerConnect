using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using Microsoft.Extensions.Configuration;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class AndroidSmsService(HttpClient client, IConfiguration config) : ISmsService
{
    public async Task SendOtpAsync(string mobileNumber, string otp, OtpPurpose purpose, CancellationToken cancellationToken = default)
    {
        var username = config["Sms:Username"];
        var password = config["Sms:Password"];
        if (!Uri.TryCreate(config["Sms:Endpoint"], UriKind.Absolute, out var uri)
            || !(uri.Scheme == "https" || (uri.IsLoopback && uri.Scheme == "http"))
            || uri.UserInfo.Length > 0 || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw Unavailable();

        using var request = new HttpRequestMessage(HttpMethod.Post, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));
        request.Content = JsonContent.Create(new
        {
            phoneNumbers = new[] { mobileNumber },
            textMessage = new { text = $"Your Kirtisagar Connect verification code is {otp}. It expires in 5 minutes." },
            ttl = 300
        });
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode) throw Unavailable();
        }
        catch (HttpRequestException) { throw Unavailable(); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { throw Unavailable(); }
    }

    private static AppException Unavailable() => new(503, "SMS_UNAVAILABLE", "SMS delivery is unavailable. Please try again later.");
}
