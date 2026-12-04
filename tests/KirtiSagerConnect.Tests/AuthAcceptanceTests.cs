using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Data.Configurations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace KirtiSagerConnect.Tests;

public class FakeSmsService : ISmsService
{
    public List<(string Mobile, string Otp, OtpPurpose Purpose)> SentMessages { get; } = new();

    public Task SendOtpAsync(string mobileNumber, string otp, OtpPurpose purpose, CancellationToken cancellationToken = default)
    {
        SentMessages.Add((mobileNumber, otp, purpose));
        return Task.CompletedTask;
    }

    public string? GetLastOtpFor(string mobileNumber) =>
        SentMessages.LastOrDefault(m => m.Mobile == mobileNumber).Otp;
}

public class MutableTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
}

public class KirtiSagerWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "TestDb_" + Guid.NewGuid().ToString("N");
    public FakeSmsService SmsService { get; } = new();
    public MutableTimeProvider TimeProvider { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureLogging(logging => logging.ClearProviders().AddConsole().SetMinimumLevel(LogLevel.Error));
        builder.UseSetting("Marketplace:StorageRoot", Path.Combine(Path.GetTempPath(), "ksc-marketplace-tests", _dbName));
        builder.UseSetting("Security:OtpHmacSecret", Guid.NewGuid().ToString("N"));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
            {
                if (int.TryParse(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT"), out var port))
                {
                    var settings = new Npgsql.NpgsqlConnectionStringBuilder
                    {
                        Host = "127.0.0.1", Port = port, Username = "ksc_test",
                        Password = Environment.GetEnvironmentVariable("KSC_TEST_PG_PASSWORD"),
                        Database = _dbName.ToLowerInvariant(), Pooling = false
                    };
                    options.UseNpgsql(settings.ConnectionString);
                }
                else options.UseInMemoryDatabase(_dbName);
            });

            services.RemoveAll<ISmsService>();
            services.AddSingleton<ISmsService>(SmsService);

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(TimeProvider);
        });
    }

    public void SeedRoles()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Database.IsRelational()) db.Database.Migrate();
        else db.Database.EnsureCreated();
        if (!db.Roles.Any())
        {
            db.Roles.AddRange(
                new Role { Id = RoleIds.Resident, Name = "Resident", Description = "Standard resident user" },
                new Role { Id = RoleIds.SocietyAdmin, Name = "SocietyAdmin", Description = "Society administration privileges" }
            );
            db.SaveChanges();
        }
    }
}

public class AuthAcceptanceTests
{
    private static (KirtiSagerWebAppFactory Factory, HttpClient Client) CreateClientWithCookies()
    {
        var factory = new KirtiSagerWebAppFactory();
        factory.SeedRoles();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
            AllowAutoRedirect = false
        });
        return (factory, client);
    }

    [Fact]
    public async Task Scenario_1_2_5_6_Register_With_Valid_Otp_Creates_Account_Sets_Cookie_And_Authenticates()
    {
        var (factory, client) = CreateClientWithCookies();
        using var _ = factory;

        var sendResp = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new
        {
            mobileNumber = "9876543210",
            purpose = "Registration"
        });
        Assert.Equal(HttpStatusCode.OK, sendResp.StatusCode);
        var otpChallenge = await sendResp.Content.ReadFromJsonAsync<SendOtpResponse>();
        Assert.NotNull(otpChallenge);

        var otp = factory.SmsService.GetLastOtpFor("+919876543210");
        Assert.NotNull(otp);
        Assert.Matches(@"^\d{6}$", otp);

        var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Abhay Sharma",
            blockNumber = "A",
            flatNumber = "101",
            mobileNumber = "9876543210",
            otpChallengeId = otpChallenge!.OtpChallengeId,
            otp
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        var setCookie = regResp.Headers.GetValues("Set-Cookie").FirstOrDefault();
        Assert.NotNull(setCookie);
        Assert.Contains("ksc_session=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);

        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Equal("Abhay Sharma", auth!.User.FullName);
        Assert.Equal("A", auth.User.BlockNumber);
        Assert.Equal("101", auth.User.FlatNumber);
        Assert.Equal("+919876543210", auth.User.MobileNumber);
        Assert.True(auth.User.IsActive);

        // Scenario 10 & 11: Subsequent app open (/auth/me) preserves session without OTP
        var meResp = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        var me = await meResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal("Abhay Sharma", me!.User.FullName);
    }

    [Fact]
    public async Task Scenario_3_Invalid_Otp_Is_Rejected()
    {
        var (factory, client) = CreateClientWithCookies();
        using var _ = factory;

        var sendResp = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new
        {
            mobileNumber = "9876543211",
            purpose = "Registration"
        });
        var otpChallenge = await sendResp.Content.ReadFromJsonAsync<SendOtpResponse>();

        var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Test User",
            blockNumber = "B",
            flatNumber = "202",
            mobileNumber = "9876543211",
            otpChallengeId = otpChallenge!.OtpChallengeId,
            otp = "000000"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, regResp.StatusCode);
    }

    [Fact]
    public async Task Scenario_4_Expired_Otp_Is_Rejected()
    {
        var (factory, client) = CreateClientWithCookies();
        using var _ = factory;

        var sendResp = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new
        {
            mobileNumber = "9876543212",
            purpose = "Registration"
        });
        var otpChallenge = await sendResp.Content.ReadFromJsonAsync<SendOtpResponse>();
        var otp = factory.SmsService.GetLastOtpFor("+919876543212")!;

        factory.TimeProvider.Advance(TimeSpan.FromMinutes(6));

        var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Expired User",
            blockNumber = "C",
            flatNumber = "303",
            mobileNumber = "9876543212",
            otpChallengeId = otpChallenge!.OtpChallengeId,
            otp
        });
        Assert.Equal(HttpStatusCode.Gone, regResp.StatusCode);
    }

    [Fact]
    public async Task Scenario_7_Duplicate_Mobile_Registration_Is_Rejected()
    {
        var (factory, client) = CreateClientWithCookies();
        using var _ = factory;

        var send1 = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new { mobileNumber = "9876543213", purpose = "Registration" });
        var c1 = await send1.Content.ReadFromJsonAsync<SendOtpResponse>();
        var otp1 = factory.SmsService.GetLastOtpFor("+919876543213")!;
        await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "First User",
            blockNumber = "A",
            flatNumber = "101",
            mobileNumber = "9876543213",
            otpChallengeId = c1!.OtpChallengeId,
            otp = otp1
        });

        var send2 = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new { mobileNumber = "+919876543213", purpose = "Registration" });
        Assert.Equal(HttpStatusCode.Conflict, send2.StatusCode);
    }

    [Fact]
    public async Task Scenario_8_9_12_13_14_Login_Logout_And_Unregistered_Login()
    {
        var (factory, client) = CreateClientWithCookies();
        using var _ = factory;

        // Scenario 9: Unregistered mobile login is rejected and does not create account
        var unregSend = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new { mobileNumber = "9999988888", purpose = "Login" });
        Assert.Equal(HttpStatusCode.NotFound, unregSend.StatusCode);

        // Register user
        var regSend = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new { mobileNumber = "9876543214", purpose = "Registration" });
        var regChallenge = await regSend.Content.ReadFromJsonAsync<SendOtpResponse>();
        var regOtp = factory.SmsService.GetLastOtpFor("+919876543214")!;
        var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Priya Patel",
            blockNumber = "D",
            flatNumber = "404",
            mobileNumber = "9876543214",
            otpChallengeId = regChallenge!.OtpChallengeId,
            otp = regOtp
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        // Scenario 12: Logout revokes session
        var logoutResp = await client.PostAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logoutResp.StatusCode);

        // After logout, /auth/me fails with 401
        var meAfterLogout = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterLogout.StatusCode);

        // Scenario 8 & 13 & 14: Login with fresh OTP preserves profile details
        var loginSend = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new { mobileNumber = "9876543214", purpose = "Login" });
        Assert.Equal(HttpStatusCode.OK, loginSend.StatusCode);
        var loginChallenge = await loginSend.Content.ReadFromJsonAsync<SendOtpResponse>();
        var loginOtp = factory.SmsService.GetLastOtpFor("+919876543214")!;

        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            mobileNumber = "9876543214",
            otpChallengeId = loginChallenge!.OtpChallengeId,
            otp = loginOtp
        });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);

        var loggedIn = await loginResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal("Priya Patel", loggedIn!.User.FullName);
        Assert.Equal("D", loggedIn.User.BlockNumber);
        Assert.Equal("404", loggedIn.User.FlatNumber);
        Assert.Equal("+919876543214", loggedIn.User.MobileNumber);
    }

    [Fact]
    public async Task Scenario_16_No_Plaintext_Otp_Or_Session_Token_In_Database()
    {
        var (factory, client) = CreateClientWithCookies();
        using var _ = factory;

        var sendResp = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new { mobileNumber = "9876543215", purpose = "Registration" });
        var challenge = await sendResp.Content.ReadFromJsonAsync<SendOtpResponse>();
        var otp = factory.SmsService.GetLastOtpFor("+919876543215")!;

        await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Security Check",
            blockNumber = "E",
            flatNumber = "505",
            mobileNumber = "9876543215",
            otpChallengeId = challenge!.OtpChallengeId,
            otp
        });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var storedChallenge = await db.OtpChallenges.FirstAsync(o => o.Id == challenge.OtpChallengeId);
        Assert.NotEqual(otp, storedChallenge.OtpHash);
        Assert.True(storedChallenge.IsConsumed);

        var storedSession = await db.AuthenticationSessions.FirstAsync();
        Assert.False(string.IsNullOrWhiteSpace(storedSession.RefreshTokenHash));
        Assert.Equal(64, storedSession.RefreshTokenHash.Length); // SHA-256 hex length
    }
}
