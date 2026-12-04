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
public class MarketplaceTests
{
    const string Root="/api/v1/marketplace/";
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web) {Converters={new JsonStringEnumConverter()}};
    static readonly Guid Category=Guid.Parse("30000000-0000-0000-0000-000000000001");
    static MarketplaceInput Input(MarketplaceType type=MarketplaceType.ForSale)=>new(type,Category,"Study desk","A useful wooden study desk in good condition.",type==MarketplaceType.GiveAway?0:500,true,ItemCondition.Good,type==MarketplaceType.Exchange?"A bookshelf":null,null,null);
    static async Task<HttpClient> Resident(KirtiSagerWebAppFactory f,string phone="+12025550130") {var c=await DirectoryTests.Resident(f,phone);c.DefaultRequestHeaders.Add("X-KSC-Request","1");return c;}
    static async Task<MarketplaceDto> Read(HttpResponseMessage r) {Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return (await r.Content.ReadFromJsonAsync<MarketplaceDto>(Json))!;}
    static Task<MarketplaceDto> Create(HttpClient c,MarketplaceInput? input=null)=>Post(c,Root+"listings",input??Input());
    static async Task<MarketplaceDto> Post<T>(HttpClient c,string path,T input)=>await Read(await c.PostAsJsonAsync(path,input,Json));
    static string PathOf(MarketplaceDto x)=>Root+"listings/"+x.Id;
    static async Task<MarketplaceDto> Status(HttpClient c,MarketplaceDto x,MarketplaceStatus status)=>await Read(await c.PatchAsJsonAsync(PathOf(x)+"/status",new MarketplaceStatusInput(status,x.Version),Json));
    static byte[] Image() {using var b=new SKBitmap(8,8);b.Erase(SKColors.Blue);using var i=SKImage.FromBitmap(b);using var data=i.Encode(SKEncodedImageFormat.Png,100);return data.ToArray();}
    static async Task<HttpResponseMessage> Upload(HttpClient c,MarketplaceDto x,byte[]? bytes=null) {
        using var form=new MultipartFormDataContent();form.Add(new ByteArrayContent(bytes??Image()),"file","photo.png");form.Add(new StringContent(x.Version.ToString()),"version");return await c.PostAsync(PathOf(x)+"/images",form);
    }

    [Fact] public async Task AuthenticationOwnershipAndOverposting()
    {
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();
        using var anonymous=f.CreateClient();
        foreach(var path in new[]{"categories","listings","listings/mine","listings/"+Guid.NewGuid()})
            Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync(Root+path)).StatusCode);
        anonymous.DefaultRequestHeaders.Add("Cookie","ksc_session=invalid");
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync(Root+"listings")).StatusCode);
        using var owner=await Resident(f);using var other=await Resident(f,"+12025550131");
        var x=await Create(owner);
        Assert.Equal(HttpStatusCode.NotFound,(await other.PutAsJsonAsync(PathOf(x),Input() with{Version=x.Version},Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await other.PatchAsJsonAsync(PathOf(x)+"/status",new MarketplaceStatusInput(MarketplaceStatus.Archived,x.Version),Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsJsonAsync(Root+"listings",new{ownerResidentId=Guid.NewGuid(),title="Forged"})).StatusCode);
        owner.DefaultRequestHeaders.Remove("X-KSC-Request");
        Assert.Equal(HttpStatusCode.Forbidden,(await owner.PostAsJsonAsync(Root+"listings",Input(),Json)).StatusCode);
        owner.DefaultRequestHeaders.Add("X-KSC-Request","1");
        var response=await owner.GetAsync(PathOf(x));Assert.Contains("no-store",response.Headers.CacheControl!.ToString());
        var raw=await response.Content.ReadAsStringAsync();Assert.DoesNotContain("flatNumber",raw);Assert.DoesNotContain("blockNumber",raw);
        (await owner.PostAsync("/api/v1/auth/logout",null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized,(await owner.GetAsync(PathOf(x))).StatusCode);
    }

    [Theory]
    [InlineData(MarketplaceType.ForSale)] [InlineData(MarketplaceType.GiveAway)]
    [InlineData(MarketplaceType.LookingToBuy)] [InlineData(MarketplaceType.Exchange)]
    public async Task CreateEachTypeAndClearIrrelevantFields(MarketplaceType type)
    {
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        var x=await Create(c,Input(type));
        Assert.Equal(type,x.ListingType);Assert.Equal(MarketplaceStatus.Active,x.Status);Assert.Equal("+12025550130",x.ContactNumber);
        if(type==MarketplaceType.GiveAway){Assert.Equal(0,x.Price);Assert.False(x.IsNegotiable);}
        var edited=await Read(await c.PutAsJsonAsync(PathOf(x),Input(MarketplaceType.LookingToBuy) with{Price=null,ItemCondition=null,ExpectedExchangeItem="stale",Version=x.Version},Json));
        Assert.Null(edited.ExpectedExchangeItem);Assert.Null(edited.Price);Assert.False(edited.IsNegotiable);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PutAsJsonAsync(PathOf(x),Input() with{Version=x.Version},Json)).StatusCode);
    }

    [Fact] public async Task ConditionalValidationAndInvalidPrices()
    {
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        MarketplaceInput[] invalid=[
            Input() with{Price=0},Input() with{Price=-1},Input() with{Price=1.001m},
            Input() with{ItemCondition=null},Input() with{CategoryId=Guid.NewGuid()},
            Input() with{ListingType=(MarketplaceType)99},Input() with{ContactPreference=(ContactPreference)99},
            Input() with{ContactNumber="javascript:alert(1)"},Input() with{Title=" "},
            Input(MarketplaceType.Exchange) with{ExpectedExchangeItem=" "},
            Input(MarketplaceType.GiveAway) with{ItemCondition=null}];
        foreach(var input in invalid) Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync(Root+"listings",input,Json)).StatusCode);
    }

    [Fact] public async Task LifecycleExpiryRenewalAndPrivateHistory()
    {
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);using var other=await Resident(f,"+12025550131");
        var x=await Create(c);x=await Status(c,x,MarketplaceStatus.Reserved);x=await Status(c,x,MarketplaceStatus.Active);
        x=await Status(c,x,MarketplaceStatus.Completed);Assert.NotNull(x.CompletedAt);
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync(PathOf(x))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync(PathOf(x)+"/renew",new MarketplaceVersionInput(x.Version),Json)).StatusCode);
        x=await Status(c,x,MarketplaceStatus.Archived);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsJsonAsync(PathOf(x),Input() with{Version=x.Version},Json)).StatusCode);
        var expired=await Create(c);
        f.TimeProvider.Advance(TimeSpan.FromDays(16));(await c.GetAsync("/api/v1/auth/me")).EnsureSuccessStatusCode();(await other.GetAsync("/api/v1/auth/me")).EnsureSuccessStatusCode();
        f.TimeProvider.Advance(TimeSpan.FromDays(15));
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync(PathOf(expired))).StatusCode);
        var page=await c.GetFromJsonAsync<MarketplacePage>(Root+"listings",Json);Assert.Empty(page!.Items);
        var own=await c.GetFromJsonAsync<MarketplacePage>(Root+"listings/mine?status=Expired",Json);Assert.Single(own!.Items);
        Assert.Equal(MarketplaceStatus.Expired,own.Items[0].Status);
        expired=await Post(c,PathOf(expired)+"/renew",new MarketplaceVersionInput(expired.Version));
        Assert.Equal(f.TimeProvider.GetUtcNow().AddDays(30),expired.ExpiresAt);
        (await other.GetAsync(PathOf(expired))).EnsureSuccessStatusCode();
    }

    [Fact] public async Task BackendFiltersAndPagination()
    {
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        await Create(c,Input() with{Title="Blue chair",Price=100});
        await Create(c,Input() with{Title="Red chair",Price=200});
        await Create(c,Input(MarketplaceType.GiveAway) with{Title="Free books",CategoryId=Guid.Parse("30000000-0000-0000-0000-000000000005")});
        var page=await c.GetFromJsonAsync<MarketplacePage>(Root+"listings?q=chair&listingType=ForSale&condition=Good&categoryId="+Category+"&minPrice=50&maxPrice=250&sort=price-desc&pageSize=1",Json);
        Assert.Equal(2,page!.Total);Assert.Equal("Red chair",Assert.Single(page.Items).Title);
        page=await c.GetFromJsonAsync<MarketplacePage>(Root+"listings?q=chair&sort=price-desc&pageSize=1&page=2",Json);
        Assert.Equal("Blue chair",Assert.Single(page!.Items).Title);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync(Root+"listings?page=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync(Root+"listings?minPrice=20&maxPrice=10")).StatusCode);
    }

    [Fact] public async Task PrivatePhotosContentLimitsReorderingDeletionAndOrphans()
    {
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);using var other=await Resident(f,"+12025550131");using var anonymous=f.CreateClient();
        var x=await Create(c);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(c,x,"<script>bad</script>"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(c,x,new byte[5*1024*1024+1])).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await Upload(other,x)).StatusCode);
        for(int n=0;n<5;n++)x=await Read(await Upload(c,x));
        Assert.Equal(5,x.Images.Count);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(c,x)).StatusCode);
        var photo=x.Images[0];
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync(photo.Url)).StatusCode);
        var result=await other.GetAsync(photo.Url);result.EnsureSuccessStatusCode();Assert.Equal("image/jpeg",result.Content.Headers.ContentType!.MediaType);Assert.Contains("no-store",result.Headers.CacheControl!.ToString());
        using(var data=SKData.CreateCopy(await result.Content.ReadAsByteArrayAsync())) using(var codec=SKCodec.Create(data)){Assert.Equal(SKEncodedImageFormat.Jpeg,codec.EncodedFormat);}
        Assert.Equal(HttpStatusCode.NotFound,(await other.DeleteAsync(photo.Url+"?version="+x.Version)).StatusCode);
        var reversed=x.Images.Reverse().Select(i=>i.Id).ToArray();
        x=await Read(await c.PutAsJsonAsync(PathOf(x)+"/images/order",new MarketplaceImageOrder(reversed,x.Version),Json));
        Assert.Equal(reversed,x.Images.Select(i=>i.Id));
        x=await Read(await c.DeleteAsync(photo.Url+"?version="+x.Version));Assert.Equal(4,x.Images.Count);
        using(var scope=f.Services.CreateScope()){
            var storage=scope.ServiceProvider.GetRequiredService<IFileStorageService>();
            using var stream=new MemoryStream(Image());var orphan=await storage.SaveImage(stream,default);
            // Advance beyond the cleanup grace period; references must remain untouched.
            f.TimeProvider.Advance(TimeSpan.FromDays(2));
            Assert.Equal(2,await scope.ServiceProvider.GetRequiredService<MarketplaceImageService>().Cleanup(default));
            Assert.DoesNotContain(storage.Files(),p=>p.Key==orphan.Key);Assert.Equal(4,storage.Files().Count());
        }
        x=await Status(c,x,MarketplaceStatus.Archived);
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync(x.Images[0].Url)).StatusCode);
        (await c.GetAsync(x.Images[0].Url)).EnsureSuccessStatusCode();
    }

    [Fact] public async Task ConcurrentOtpCanOnlyBeConsumedOnceOnPostgres()
    {
        if(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT")==null)return;
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        var r=await c.PostAsJsonAsync("/api/v1/auth/send-otp",new{mobileNumber="+12025550130",purpose="Login"});
        var challenge=(await r.Content.ReadFromJsonAsync<SendOtpResponse>())!;
        var payload=new{mobileNumber="+12025550130",otpChallengeId=challenge.OtpChallengeId,otp=f.SmsService.GetLastOtpFor("+12025550130")};
        var results=await Task.WhenAll(Enumerable.Range(0,6).Select(_=>c.PostAsJsonAsync("/api/v1/auth/login",payload)));
        Assert.Single(results,r=>r.StatusCode==HttpStatusCode.OK);
        Assert.Equal(5,results.Count(r=>r.StatusCode==HttpStatusCode.Unauthorized));
    }

    [Fact] public async Task ConcurrentImageUploadKeepsCountAndVersionOnPostgres()
    {
        if(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT")==null)return;
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);var x=await Create(c);
        for(int n=0;n<4;n++)x=await Read(await Upload(c,x));
        var results=await Task.WhenAll(Upload(c,x),Upload(c,x));
        Assert.Single(results,r=>r.StatusCode==HttpStatusCode.OK);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
        var updated=await Read(await c.GetAsync(PathOf(x)));Assert.Equal(5,updated.Images.Count);
    }

    [Fact] public async Task ProfessionTypesAndTransitionsRemainCompatible()
    {
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        var response=await c.PostAsJsonAsync("/api/v1/businesses",new{listingType="Business",name="Test workshop",category="other",mobile="+12025550130",address="Optional address"});
        response.EnsureSuccessStatusCode();var path=response.Headers.Location!;
        var job=await c.PatchAsJsonAsync(path,new{listingType="Job",jobTitle="Developer",companyName="Test Company",jobProfession="IT",mobile="+12025550130"});
        job.EnsureSuccessStatusCode();var j=await job.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal("Job",j.GetProperty("listingType").GetString());
        var other=await c.PatchAsJsonAsync(path,new{listingType="Other",name="Tutor",category="other",mobile="+12025550130"});
        other.EnsureSuccessStatusCode();j=await other.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(JsonValueKind.Null,j.GetProperty("jobTitle").ValueKind);
        var business=await c.PatchAsJsonAsync(path,new{listingType="Business",name="Workshop",category="other",mobile="+12025550130"});
        business.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PatchAsJsonAsync(path,new{listingType="Job",jobTitle="",companyName="",jobProfession="IT"})).StatusCode);
    }
}
