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

public class CommunityTests
{
    const string Root="/api/v1/community/posts";
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){Converters={new JsonStringEnumConverter()}};
    internal static async Task<HttpClient> Resident(KirtiSagerWebAppFactory f,string phone="+12025550201"){var c=await DirectoryTests.Resident(f,phone);c.DefaultRequestHeaders.Add("X-KSC-Request","1");return c;}
    static CommunityPostInput Input(CommunityPostType type=CommunityPostType.AskCommunity)=>new(type,"Community question","Can a neighbour help with this question?",CommunityContact.None,Guid.NewGuid(),null);
    static string PathOf(CommunityPostDto p)=>Root+"/"+p.Id;
    static async Task<T> Read<T>(HttpResponseMessage r){Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return (await r.Content.ReadFromJsonAsync<T>(Json))!;}
    static async Task<CommunityPostDto> Create(HttpClient c,CommunityPostInput? input=null)=>await Read<CommunityPostDto>(await c.PostAsJsonAsync(Root,input??Input(),Json));
    static async Task<CommunityPostDto> Status(HttpClient c,CommunityPostDto p,CommunityStatus s)=>await Read<CommunityPostDto>(await c.PatchAsJsonAsync(PathOf(p)+"/status",new CommunityStatusInput(s,p.ConcurrencyVersion),Json));
    static async Task<CommunityCommentDto> Comment(HttpClient c,CommunityPostDto p,string content,Guid? parent=null)=>await Read<CommunityCommentDto>(await c.PostAsJsonAsync(PathOf(p)+"/comments",new CommunityCommentInput(content,parent,Guid.NewGuid()),Json));
    static async Task<HttpResponseMessage> Delete(HttpClient c,string path,Guid version){using var r=new HttpRequestMessage(HttpMethod.Delete,path);r.Headers.TryAddWithoutValidation("If-Match",version.ToString());return await c.SendAsync(r);}
    static byte[] Image(){using var bitmap=new SKBitmap(8,8);bitmap.Erase(SKColors.Blue);using var i=SKImage.FromBitmap(bitmap);using var data=i.Encode(SKEncodedImageFormat.Png,90);return data.ToArray();}
    static async Task<HttpResponseMessage> Upload(HttpClient c,CommunityPostDto p,Guid key,byte[]? bytes=null){using var form=new MultipartFormDataContent();form.Add(new ByteArrayContent(bytes??Image()),"file","test.png");form.Add(new StringContent(p.ConcurrencyVersion.ToString()),"concurrencyVersion");form.Add(new StringContent(key.ToString()),"clientRequestId");return await c.PostAsync(PathOf(p)+"/images",form);}

    [Theory]
    [InlineData(CommunityPostType.GeneralDiscussion)][InlineData(CommunityPostType.AskCommunity)][InlineData(CommunityPostType.RequestHelp)]
    [InlineData(CommunityPostType.LostItem)][InlineData(CommunityPostType.FoundItem)][InlineData(CommunityPostType.Suggestion)]
    public async Task EveryTypePublishesWithPrivateContactsAndIdempotency(CommunityPostType type){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        var input=Input(type);var p=await Create(c,input);var retry=await Create(c,input);
        Assert.Equal(p.Id,retry.Id);Assert.Equal(type,p.PostType);Assert.Null(p.ContactNumber);Assert.Equal(p.CreatedAt,p.UpdatedAt);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync(Root,input with{Title="Different content"},Json)).StatusCode);
        var changed=await Read<CommunityPostDto>(await c.PutAsJsonAsync(PathOf(p),input with{ContactPreference=CommunityContact.Both,ConcurrencyVersion=p.ConcurrencyVersion},Json));
        Assert.Equal("+12025550201",changed.ContactNumber);
        var feed=(await c.GetFromJsonAsync<CommunityPage<CommunityPostDto>>(Root,Json))!;
        Assert.Null(Assert.Single(feed.Items).ContactNumber);
        changed=await Read<CommunityPostDto>(await c.PutAsJsonAsync(PathOf(p),input with{ConcurrencyVersion=changed.ConcurrencyVersion},Json));Assert.Null(changed.ContactNumber);
        if(type is CommunityPostType.GeneralDiscussion or CommunityPostType.Suggestion)
            Assert.Equal(HttpStatusCode.Conflict,(await c.PatchAsJsonAsync(PathOf(p)+"/status",new CommunityStatusInput(CommunityStatus.Resolved,changed.ConcurrencyVersion),Json)).StatusCode);
        else{changed=await Status(c,changed,CommunityStatus.Resolved);Assert.NotNull(changed.ResolvedAt);changed=await Status(c,changed,CommunityStatus.Active);Assert.Null(changed.ResolvedAt);}
    }

    [Fact]public async Task AuthorizationValidationCsrfAndArchivedPrivacy(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var anonymous=f.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync(Root)).StatusCode);
        using var owner=await Resident(f);using var other=await Resident(f,"+12025550202");
        var p=await Create(owner);
        var response=await other.PutAsJsonAsync(PathOf(p),Input() with{ConcurrencyVersion=p.ConcurrencyVersion},Json);
        Assert.Equal(HttpStatusCode.NotFound,response.StatusCode);Assert.Equal("application/problem+json",response.Content.Headers.ContentType!.MediaType);
        var problem=await response.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(404,problem.GetProperty("status").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsJsonAsync(Root,new{authorUserId=Guid.NewGuid(),title="Forged"})).StatusCode);
        foreach(var input in new[]{Input() with{Title=" "},Input() with{Description=""},Input() with{PostType=(CommunityPostType)99},Input() with{ContactPreference=(CommunityContact)99},Input() with{Title=new string('x',121)}})
            Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsJsonAsync(Root,input,Json)).StatusCode);
        owner.DefaultRequestHeaders.Remove("X-KSC-Request");Assert.Equal(HttpStatusCode.Forbidden,(await owner.PutAsJsonAsync(PathOf(p)+"/like",new{})).StatusCode);owner.DefaultRequestHeaders.Add("X-KSC-Request","1");
        p=await Status(owner,p,CommunityStatus.Archived);
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync(PathOf(p))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync(PathOf(p)+"/comments")).StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<CommunityPage<CommunityPostDto>>(Root,Json))!.Items);
        Assert.Single((await owner.GetFromJsonAsync<CommunityPage<CommunityPostDto>>(Root+"/mine?status=Archived",Json))!.Items);
        var own=await owner.GetAsync(PathOf(p));Assert.Contains("no-store",own.Headers.CacheControl!.ToString());Assert.Equal("nosniff",own.Headers.GetValues("X-Content-Type-Options").Single());
        (await other.PostAsync("/api/v1/auth/logout",null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized,(await other.GetAsync(Root)).StatusCode);
        using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user=await db.Users.SingleAsync(x=>x.MobileNumber=="+12025550201");user.IsActive=false;await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Unauthorized,(await owner.GetAsync(Root)).StatusCode);
    }

    [Fact]public async Task CommentsAreBoundedOwnedOneLevelAndPreserveRemovedParentReplies(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var owner=await Resident(f);using var other=await Resident(f,"+12025550202");var p=await Create(owner);
        var root=await Comment(other,p,"Parent comment");
        var reply=await Comment(owner,p,"Reply",root.Id);
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsJsonAsync(PathOf(p)+"/comments",new CommunityCommentInput("Too deep",reply.Id,Guid.NewGuid()),Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await owner.PutAsJsonAsync(PathOf(p)+"/comments/"+root.Id,new CommunityCommentEdit("Forged edit",root.ConcurrencyVersion),Json)).StatusCode);
        root=await Read<CommunityCommentDto>(await other.PutAsJsonAsync(PathOf(p)+"/comments/"+root.Id,new CommunityCommentEdit("<script>plain text</script>",root.ConcurrencyVersion),Json));
        Assert.Equal("<script>plain text</script>",root.Content);
        var removed=await Read<CommunityCommentDto>(await Delete(other,PathOf(p)+"/comments/"+root.Id,root.ConcurrencyVersion));
        Assert.Null(removed.Content);Assert.Null(removed.AuthorName);Assert.Equal(1,removed.ReplyCount);
        var replies=await owner.GetFromJsonAsync<CommunityPage<CommunityCommentDto>>(PathOf(p)+"/comments?parentCommentId="+root.Id,Json);Assert.Equal(reply.Id,Assert.Single(replies!.Items).Id);
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsJsonAsync(PathOf(p)+"/comments",new CommunityCommentInput("Removed parent",root.Id,Guid.NewGuid()),Json)).StatusCode);
        for(int i=0;i<3;i++)await Comment(other,p,"Comment "+i);
        var page=await owner.GetFromJsonAsync<CommunityPage<CommunityCommentDto>>(PathOf(p)+"/comments?pageSize=2&page=2",Json);Assert.Equal(4,page!.Total);Assert.Equal(2,page.Items.Count);
        p=await Status(owner,p,CommunityStatus.Resolved);
        Assert.Equal(HttpStatusCode.Conflict,(await other.PostAsJsonAsync(PathOf(p)+"/comments",new CommunityCommentInput("Closed",null,Guid.NewGuid()),Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await owner.PutAsJsonAsync(PathOf(p)+"/comments/"+reply.Id,new CommunityCommentEdit("Closed edit",reply.ConcurrencyVersion),Json)).StatusCode);
        (await Delete(owner,PathOf(p)+"/comments/"+reply.Id,reply.ConcurrencyVersion)).EnsureSuccessStatusCode();
        p=await Status(owner,p,CommunityStatus.Active);await Comment(other,p,"Reopened");
    }

    [Fact]public async Task LikesAndReportsAreIdempotentAndPrivate(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var owner=await Resident(f);using var other=await Resident(f,"+12025550202");var p=await Create(owner);
        for(int i=0;i<3;i++){var like=await Read<CommunityLikeDto>(await other.PutAsJsonAsync(PathOf(p)+"/like",new{}));Assert.Equal(1,like.LikeCount);Assert.True(like.LikedByMe);}
        (await owner.PutAsJsonAsync(PathOf(p)+"/like",new{})).EnsureSuccessStatusCode();
        for(int i=0;i<2;i++){var unlike=await Read<CommunityLikeDto>(await other.DeleteAsync(PathOf(p)+"/like"));Assert.Equal(1,unlike.LikeCount);Assert.False(unlike.LikedByMe);}
        var input=new CommunityReportInput(CommunityReportReason.Privacy,"Private test report");
        var a=await Read<CommunityReportReceipt>(await other.PostAsJsonAsync(PathOf(p)+"/reports",input,Json));
        var b=await Read<CommunityReportReceipt>(await other.PostAsJsonAsync(PathOf(p)+"/reports",input,Json));Assert.Equal(a.Id,b.Id);
        var comment=await Comment(owner,p,"Reportable comment");
        (await other.PostAsJsonAsync(PathOf(p)+"/comments/"+comment.Id+"/reports",input,Json)).EnsureSuccessStatusCode();
        var detail=await owner.GetStringAsync(PathOf(p));Assert.DoesNotContain("Private test report",detail);Assert.DoesNotContain("reporter",detail,StringComparison.OrdinalIgnoreCase);
        using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();Assert.Equal(2,await db.CommunityContentReports.CountAsync());
    }

    [Fact]public async Task FiltersPaginationAndStaleEdits(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        var p=await Create(c,Input(CommunityPostType.LostItem) with{Title="Lost blue keys"});
        await Create(c,Input(CommunityPostType.FoundItem) with{Title="Found blue keys"});
        await Create(c,Input(CommunityPostType.Suggestion) with{Title="Garden suggestion"});
        var page=await c.GetFromJsonAsync<CommunityPage<CommunityPostDto>>(Root+"?filter=lost-found&q=blue&pageSize=1",Json);Assert.Equal(2,page!.Total);Assert.Single(page.Items);
        p=await Status(c,p,CommunityStatus.Resolved);
        page=await c.GetFromJsonAsync<CommunityPage<CommunityPostDto>>(Root+"?status=Resolved",Json);Assert.Single(page!.Items);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PatchAsJsonAsync(PathOf(p)+"/status",new CommunityStatusInput(CommunityStatus.Active,Guid.NewGuid()),Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync(Root+"?pageSize=1000")).StatusCode);
    }

    [Fact]public async Task PhotosEnforceContentCountOwnershipRetriesAndSharedCleanup(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);using var other=await Resident(f,"+12025550202");using var anonymous=f.CreateClient();
        var p=await Create(c);var key=Guid.NewGuid();
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(c,p,key,"not an image"u8.ToArray())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(c,p,key,new byte[5*1024*1024+1])).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await Upload(other,p,key)).StatusCode);
        var original=p;p=await Read<CommunityPostDto>(await Upload(c,p,key));
        var retry=await Read<CommunityPostDto>(await Upload(c,original,key));Assert.Equal(p.Images[0].Id,Assert.Single(retry.Images).Id);
        for(int i=0;i<2;i++)p=await Read<CommunityPostDto>(await Upload(c,p,Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest,(await Upload(c,p,Guid.NewGuid())).StatusCode);
        var photo=p.Images[0];Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync(photo.Url)).StatusCode);
        (await other.GetAsync(photo.Url)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound,(await Delete(other,photo.Url,p.ConcurrencyVersion)).StatusCode);
        p=await Read<CommunityPostDto>(await Delete(c,photo.Url,p.ConcurrencyVersion));
        var marketplace=await c.PostAsJsonAsync("/api/v1/marketplace/listings",new{listingType="GiveAway",categoryId="30000000-0000-0000-0000-000000000001",title="Shared cleanup test",description="Synthetic marketplace record",price=0,itemCondition="Good",contactPreference="Call"});
        var market=await Read<MarketplaceDto>(marketplace);
        using(var form=new MultipartFormDataContent()){form.Add(new ByteArrayContent(Image()),"file","market.png");form.Add(new StringContent(market.Version.ToString()),"version");(await c.PostAsync("/api/v1/marketplace/listings/"+market.Id+"/images",form)).EnsureSuccessStatusCode();}
        using(var scope=f.Services.CreateScope()){
            var storage=scope.ServiceProvider.GetRequiredService<IFileStorageService>();using var input=new MemoryStream(Image());await storage.SaveImage(input,default);
            f.TimeProvider.Advance(TimeSpan.FromDays(2));
            Assert.Equal(2,await scope.ServiceProvider.GetRequiredService<PrivateImageCleanup>().Run(default));Assert.Equal(3,storage.Files().Count());
        }
        p=await Status(c,p,CommunityStatus.Archived);Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync(p.Images[0].Url)).StatusCode);(await c.GetAsync(p.Images[0].Url)).EnsureSuccessStatusCode();
    }

    [Fact]public async Task PostgreSqlConcurrentLikesCreatesCommentsAndUploads(){
        if(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT")==null)return;
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var c=await Resident(f);
        var input=Input();var posts=await Task.WhenAll(Enumerable.Range(0,4).Select(_=>Create(c,input)));Assert.Single(posts.Select(p=>p.Id).Distinct());var p=posts[0];
        var likes=await Task.WhenAll(Enumerable.Range(0,6).Select(_=>c.PutAsJsonAsync(PathOf(p)+"/like",new{})));
        foreach(var r in likes)Assert.Equal(1,(await Read<CommunityLikeDto>(r)).LikeCount);
        var comment=new CommunityCommentInput("Concurrent comment",null,Guid.NewGuid());
        var responses=await Task.WhenAll(Enumerable.Range(0,4).Select(_=>c.PostAsJsonAsync(PathOf(p)+"/comments",comment,Json)));
        var comments=new List<CommunityCommentDto>();foreach(var r in responses)comments.Add(await Read<CommunityCommentDto>(r));Assert.Single(comments.Select(c=>c.Id).Distinct());
        var imageKey=Guid.NewGuid();var images=await Task.WhenAll(Upload(c,p,imageKey),Upload(c,p,imageKey));
        foreach(var r in images)Assert.Single((await Read<CommunityPostDto>(r)).Images);
    }
}
