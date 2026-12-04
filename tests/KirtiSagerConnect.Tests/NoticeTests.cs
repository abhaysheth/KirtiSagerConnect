using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KirtiSagerConnect.Tests;

public sealed class NoticeTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    [Fact]
    public async Task PublisherAuthorizationReadTrackingExpiryAndRevocation()
    {
        using var f = new KirtiSagerWebAppFactory(); f.SeedRoles();
        using var author = await CommunityTests.Resident(f,"+12025550310");
        using var reader = await CommunityTests.Resident(f,"+12025550311");
        var input = new NoticeInput(NoticeCategory.WaterSupply,NoticePriority.Urgent,"Water interruption","Water supply will resume shortly.",true,f.TimeProvider.GetUtcNow().AddHours(2),Guid.NewGuid(),null);
        Assert.Equal(HttpStatusCode.Forbidden,(await author.PostAsJsonAsync("/api/v1/notices",input,Json)).StatusCode);
        using var scope = f.Services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id=await db.Users.Where(x=>x.MobileNumber=="+12025550310").Select(x=>x.Id).SingleAsync();
        var permission=new PublisherPermissionService(db,f.TimeProvider);
        await permission.Change(id,true,"test-operator","Synthetic notice test");
        var created=await author.PostAsJsonAsync("/api/v1/notices",input,Json);
        Assert.Equal(HttpStatusCode.Created,created.StatusCode);
        var notice=(await created.Content.ReadFromJsonAsync<NoticeDto>(Json))!;
        var retry=await author.PostAsJsonAsync("/api/v1/notices",input,Json);
        Assert.Equal(notice.Id,(await retry.Content.ReadFromJsonAsync<NoticeDto>(Json))!.Id);
        var count=await reader.GetFromJsonAsync<JsonElement>("/api/v1/notices/unread-count"); Assert.Equal(1,count.GetProperty("count").GetInt32());
        Assert.Equal(HttpStatusCode.OK,(await reader.PutAsJsonAsync($"/api/v1/notices/{notice.Id}/read",new{})).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await reader.PutAsJsonAsync($"/api/v1/notices/{notice.Id}/read",new{})).StatusCode);
        Assert.Equal(1,await db.SocietyNoticeReads.CountAsync());
        count=await reader.GetFromJsonAsync<JsonElement>("/api/v1/notices/unread-count");Assert.Equal(0,count.GetProperty("count").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden,(await reader.PutAsJsonAsync($"/api/v1/notices/{notice.Id}",input with{ConcurrencyVersion=notice.ConcurrencyVersion},Json)).StatusCode);
        await permission.Change(id,false,"test-operator","Revocation test");
        Assert.Equal(HttpStatusCode.Forbidden,(await author.PutAsJsonAsync($"/api/v1/notices/{notice.Id}",input with{ConcurrencyVersion=notice.ConcurrencyVersion},Json)).StatusCode);
        f.TimeProvider.Advance(TimeSpan.FromHours(3));
        var feed=(await reader.GetFromJsonAsync<CommunityPage<NoticeDto>>("/api/v1/notices",Json))!;Assert.Empty(feed.Items);
        Assert.Equal(HttpStatusCode.NotFound,(await reader.GetAsync($"/api/v1/notices/{notice.Id}")).StatusCode);
        Assert.Single(await db.NoticeChangeAudits.ToListAsync());
    }
}
