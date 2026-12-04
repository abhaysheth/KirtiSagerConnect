using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KirtiSagerConnect.Core.DTOs;
using Microsoft.Net.Http.Headers;

namespace KirtiSagerConnect.Tests;

public class DirectoryTests
{
    private const string Root = "/api/v1/";
    internal static async Task<HttpClient> Resident(KirtiSagerWebAppFactory factory, string mobile)
    {
        var client = factory.CreateClient();
        var challenge = await client.PostAsJsonAsync(Root + "auth/send-otp", new { mobileNumber = mobile, purpose = "Registration" });
        challenge.EnsureSuccessStatusCode();
        var result = await challenge.Content.ReadFromJsonAsync<SendOtpResponse>();
        var registration = await client.PostAsJsonAsync(Root + "auth/register", new
        {
            mobileNumber = mobile,
            fullName = "Test Resident",
            blockNumber = "T",
            flatNumber = "1",
            otpChallengeId = result!.OtpChallengeId,
            otp = factory.SmsService.GetLastOtpFor(mobile)
        });
        registration.EnsureSuccessStatusCode();
        return client;
    }

    [Fact]
    public async Task BusinessOwnershipVisibilityAndSessionRenewal()
    {
        using var factory = new KirtiSagerWebAppFactory();
        factory.SeedRoles();
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Root + "businesses")).StatusCode);
        using var owner = await Resident(factory, "+12025550101");
        using var other = await Resident(factory, "+12025550102");
        var result = await owner.PostAsJsonAsync(Root + "businesses", new { name = "Test bakery", category = "food", mobile = "+12025550103" });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        var path = result.Headers.Location!;
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync(path)).StatusCode);
        var rows = await other.GetFromJsonAsync<JsonElement>(Root + "businesses?category=food&q=bakery");
        Assert.Single(rows.EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await other.PatchAsJsonAsync(path, new { active = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PatchAsJsonAsync(path, new { ownerId = Guid.NewGuid() })).StatusCode);
        (await owner.PatchAsJsonAsync(path, new { active = false })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<JsonElement>(Root + "businesses")).EnumerateArray());
        Assert.Single((await owner.GetFromJsonAsync<JsonElement>(Root + "me/businesses")).EnumerateArray());

        factory.TimeProvider.Advance(TimeSpan.FromDays(16));
        var me = await owner.GetAsync(Root + "auth/me");
        me.EnsureSuccessStatusCode();
        var renewed = SetCookieHeaderValue.Parse(me.Headers.GetValues("Set-Cookie").Single());
        Assert.Equal(factory.TimeProvider.GetUtcNow().AddDays(30), renewed.Expires);
        (await owner.PostAsync(Root + "auth/logout", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync(Root + "businesses")).StatusCode);
    }

    [Fact]
    public async Task SharedNumbersRequireConfirmationAndRecommendationsRemainIndependent()
    {
        using var factory = new KirtiSagerWebAppFactory();
        factory.SeedRoles();
        using var first = await Resident(factory, "+12025550104");
        using var second = await Resident(factory, "+12025550105");
        var path = Root + "vendor-recommendations";
        if (Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT") != null)
        {
            var concurrent = new { name = "Shared contact", category = "cleaning", mobile = "+12025550109" };
            var responses = await Task.WhenAll(first.PostAsJsonAsync(path, concurrent), second.PostAsJsonAsync(path, concurrent));
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        }
        var vendor = new { name = "Test Plumber", category = "plumbing", mobile = "+1 202 555 0106" };
        var created = await first.PostAsJsonAsync(path, vendor);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("vendorId").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await second.PostAsJsonAsync(path, vendor)).StatusCode);
        var confirmed = new { vendor.name, vendor.category, mobile = "+12025550106", vendorId = id, note = "Private test note" };
        Assert.Equal(HttpStatusCode.Created, (await second.PostAsJsonAsync(path, confirmed)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await second.PostAsJsonAsync(path, confirmed)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await second.PostAsJsonAsync(path, new { name = "Other", vendor.category, vendor.mobile, vendorId = id })).StatusCode);
        var separate = await first.PostAsJsonAsync(path, new { name = "Other", vendor.category, vendor.mobile, distinct = true });
        Assert.Equal(HttpStatusCode.Created, separate.StatusCode);
        var detail = await first.GetFromJsonAsync<JsonElement>(Root + "vendors/" + id);
        Assert.Equal(2, detail.GetProperty("count").GetInt32());
        Assert.False(detail.TryGetProperty("note", out _));
        var mine = await second.GetFromJsonAsync<JsonElement>(Root + "me/vendor-recommendations");
        Assert.Single(mine.EnumerateArray(), r => r.GetProperty("vendor").GetProperty("id").GetGuid() == id);
    }
}
