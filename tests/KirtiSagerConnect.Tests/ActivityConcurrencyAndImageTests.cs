using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
namespace KirtiSagerConnect.Tests;
public sealed class ActivityConcurrencyAndImageTests
{
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){Converters={new JsonStringEnumConverter()}};
    static byte[] Image(){using var bitmap=new SKBitmap(12,9);bitmap.Erase(SKColors.Green);using var image=SKImage.FromBitmap(bitmap);using var data=image.Encode(SKEncodedImageFormat.Png,90);return data.ToArray();}
    static async Task<HttpResponseMessage> Upload(HttpClient c,string root,Guid version,Guid key,byte[]? bytes=null){
        using var form=new MultipartFormDataContent();form.Add(new ByteArrayContent(bytes??Image()),"file","synthetic.png");form.Add(new StringContent(version.ToString()),"concurrencyVersion");form.Add(new StringContent(key.ToString()),"clientRequestId");return await c.PostAsync(root+"/images",form);
    }
    [Fact]public async Task PostgreSqlCapacityAndDuplicateCreationAreAtomic(){
        if(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT")==null)return;
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550501");using var b=await CommunityTests.Resident(f,"+12025550502");using var c=await CommunityTests.Resident(f,"+12025550503");
        var input=ActivityTests.Event(f,capacity:1);
        var creations=await Task.WhenAll(Enumerable.Range(0,4).Select(_=>a.PostAsJsonAsync("/api/v1/events",input,Json)));
        var entries=await Task.WhenAll(creations.Select(ActivityTests.Read<EventDto>));Assert.Single(entries.Select(e=>e.Id).Distinct());
        var e=entries[0];var path="/api/v1/events/"+e.Id;
        var responses=await Task.WhenAll(b.PutAsJsonAsync(path+"/participation",new ParticipationInput(ParticipationStatus.Going),Json),c.PutAsJsonAsync(path+"/participation",new ParticipationInput(ParticipationStatus.Going),Json));
        Assert.Single(responses,r=>r.StatusCode==HttpStatusCode.OK);Assert.Single(responses,r=>r.StatusCode==HttpStatusCode.Conflict);
        using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();Assert.Equal(1,await db.SocietyEventParticipations.CountAsync(p=>p.Status==ParticipationStatus.Going));
    }
    [Fact]public async Task NoticeReadPriorityArchiveAndImagesRemainPrivate(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550504");using var b=await CommunityTests.Resident(f,"+12025550505");using var anon=f.CreateClient();
        await ActivityTests.Grant(f,"+12025550504");
        var input=new NoticeInput(NoticeCategory.Security,NoticePriority.Urgent,"Gate update","Synthetic important notice",true,null,Guid.NewGuid(),null);
        var n=await ActivityTests.Read<NoticeDto>(await a.PostAsJsonAsync("/api/v1/notices",input,Json));var root="/api/v1/notices/"+n.Id;
        var key=Guid.NewGuid();n=await ActivityTests.Read<NoticeDto>(await Upload(a,root,n.ConcurrencyVersion,key));
        n=await ActivityTests.Read<NoticeDto>(await Upload(a,root,n.ConcurrencyVersion,key));
        Assert.Single((await a.GetFromJsonAsync<CommunityImageDto[]>(root+"/images",Json))!);
        Assert.Equal(HttpStatusCode.Forbidden,(await Upload(b,root,n.ConcurrencyVersion,Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(a,root,n.ConcurrencyVersion,Guid.NewGuid(),[1,2,3])).StatusCode);
        for(int i=0;i<2;i++)n=await ActivityTests.Read<NoticeDto>(await Upload(a,root,n.ConcurrencyVersion,Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(a,root,n.ConcurrencyVersion,Guid.NewGuid())).StatusCode);
        var photos=(await a.GetFromJsonAsync<CommunityImageDto[]>(root+"/images",Json))!;
        Assert.Equal(HttpStatusCode.Unauthorized,(await anon.GetAsync(photos[0].Url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await b.GetAsync(photos[0].Url)).StatusCode);
        Assert.Contains("no-store",(await b.GetAsync(photos[0].Url)).Headers.CacheControl!.ToString());
        n=await ActivityTests.Read<NoticeDto>(await a.PutAsJsonAsync(root+"/images/order",new CommunityImageOrder(photos.Reverse().Select(x=>x.Id).ToArray(),n.ConcurrencyVersion),Json));
        var reads=await Task.WhenAll(Enumerable.Range(0,3).Select(_=>b.PutAsJsonAsync(root+"/read",new{})));Assert.All(reads,r=>Assert.Equal(HttpStatusCode.OK,r.StatusCode));
        n=await ActivityTests.Read<NoticeDto>(await a.PutAsJsonAsync(root,input with{Title="Updated title",ConcurrencyVersion=n.ConcurrencyVersion},Json));
        var count=await b.GetFromJsonAsync<JsonElement>("/api/v1/notices/unread-count");Assert.Equal(0,count.GetProperty("count").GetInt32());
        Assert.Single((await b.GetFromJsonAsync<CommunityPage<NoticeDto>>("/api/v1/notices?priority=Urgent&category=Security&q=updated",Json))!.Items);
        var summary=await b.GetFromJsonAsync<JsonElement>("/api/v1/dashboard/summary");Assert.Equal(n.Id,summary.GetProperty("importantNotice").GetProperty("id").GetGuid());
        n=await ActivityTests.Read<NoticeDto>(await a.PatchAsJsonAsync(root+"/status",new NoticeArchiveInput(n.ConcurrencyVersion),Json));
        Assert.Equal(HttpStatusCode.NotFound,(await b.GetAsync(photos[0].Url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await a.GetAsync(photos[0].Url)).StatusCode);
        Assert.Empty((await b.GetFromJsonAsync<CommunityPage<NoticeDto>>("/api/v1/notices",Json))!.Items);
    }
    [Fact]public async Task EventCoverReplacementReportingAndCleanup(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550506");using var b=await CommunityTests.Resident(f,"+12025550507");
        var e=await ActivityTests.Read<EventDto>(await a.PostAsJsonAsync("/api/v1/events",ActivityTests.Event(f),Json));var path="/api/v1/events/"+e.Id;
        e=await ActivityTests.Read<EventDto>(await Upload(a,path,e.ConcurrencyVersion,Guid.NewGuid()));var old=e.Images.Single();
        e=await ActivityTests.Read<EventDto>(await Upload(a,path,e.ConcurrencyVersion,Guid.NewGuid()));Assert.Single(e.Images);Assert.NotEqual(old.Id,e.Images[0].Id);
        var report=new CommunityReportInput(CommunityReportReason.Spam,"Synthetic report");
        var receipt=await ActivityTests.Read<CommunityReportReceipt>(await b.PostAsJsonAsync(path+"/reports",report,Json));
        Assert.Equal(receipt.Id,(await ActivityTests.Read<CommunityReportReceipt>(await b.PostAsJsonAsync(path+"/reports",report,Json))).Id);
        Assert.Equal(HttpStatusCode.MethodNotAllowed,(await b.GetAsync(path+"/reports")).StatusCode);
        var ride=await ActivityTests.Read<RideDto>(await a.PostAsJsonAsync("/api/v1/carpool/listings",ActivityTests.Ride(),Json));
        await ActivityTests.Read<CommunityReportReceipt>(await b.PostAsJsonAsync("/api/v1/carpool/listings/"+ride.Id+"/reports",report,Json));
        await ActivityTests.Grant(f,"+12025550506");
        var n=await ActivityTests.Read<NoticeDto>(await a.PostAsJsonAsync("/api/v1/notices",new NoticeInput(NoticeCategory.General,NoticePriority.Normal,"Photo notice","Synthetic notice",false,null,Guid.NewGuid(),null),Json));
        n=await ActivityTests.Read<NoticeDto>(await Upload(a,"/api/v1/notices/"+n.Id,n.ConcurrencyVersion,Guid.NewGuid()));
        using var scope=f.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<IFileStorageService>();
        f.TimeProvider.Advance(TimeSpan.FromDays(2));Assert.Equal(1,await scope.ServiceProvider.GetRequiredService<PrivateImageCleanup>().Run(default));Assert.Equal(2,storage.Files().Count());
    }
}
