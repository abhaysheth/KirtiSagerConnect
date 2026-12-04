using System.ComponentModel.DataAnnotations;
using System.Threading.RateLimiting;
using KirtiSagerConnect.Api.Services;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace KirtiSagerConnect.Api.Controllers;

[ApiController,Route("api/v1/community"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CommunityController(CommunityService community,CommunityImageService images,ISessionService sessions,IWebHostEnvironment environment):Controller
{
    Guid user;
    static readonly PartitionedRateLimiter<(string Key,int Limit)> Limits=PartitionedRateLimiter.Create<(string Key,int Limit),string>(x=>RateLimitPartition.GetFixedWindowLimiter(x.Key,_=>new FixedWindowRateLimiterOptions{PermitLimit=x.Limit,Window=TimeSpan.FromHours(1),AutoReplenishment=true,QueueLimit=0}));
    public override async Task OnActionExecutionAsync(ActionExecutingContext context,ActionExecutionDelegate next){
        user=await ResidentSession.Require(HttpContext,sessions,environment);
        if(!HttpMethods.IsGet(Request.Method)){
            var path=Request.Path.Value!;
            var group=path.EndsWith("/reports")?"reports":path.EndsWith("/like")?"likes":path.Contains("/images")?"images":path.Contains("/comments")?"comments":"posts";
            var limit=group switch{"reports"=>10,"likes"=>120,"images"=>30,"comments"=>60,_=>30};
            if(group=="posts"&&HttpMethods.IsPost(Request.Method)){group="create";limit=10;}
            using var lease=await Limits.AcquireAsync((user+":"+group,limit),1,HttpContext.RequestAborted);
            if(!lease.IsAcquired){Response.Headers.RetryAfter="3600";throw new AppException(429,"RATE_LIMIT","Too many requests. Please try again later.");}
        }
        await next();
    }
    Guid Version()=>Guid.TryParse(Request.Headers.IfMatch.ToString().Trim('"'),out var value)?value:throw CommunityService.Invalid("A valid If-Match version is required.");
    [HttpGet("posts")]public Task<CommunityPage<CommunityPostDto>> Browse([FromQuery]CommunityQuery query,CancellationToken ct)=>community.Browse(user,query,false,ct);
    [HttpGet("posts/mine")]public Task<CommunityPage<CommunityPostDto>> Mine([FromQuery]CommunityQuery query,CancellationToken ct)=>community.Browse(user,query,true,ct);
    [HttpGet("posts/{id:guid}")]public async Task<CommunityPostDto> Detail(Guid id,CancellationToken ct){await community.Get(user,id,false,ct);return await community.View(user,id,ct);}
    [HttpPost("posts")]public async Task<IActionResult> Create(CommunityPostInput input,CancellationToken ct){var p=await community.Create(user,input,ct);return CreatedAtAction(nameof(Detail),new{id=p.Id},p);}
    [HttpPut("posts/{id:guid}")]public Task<CommunityPostDto> Edit(Guid id,CommunityPostInput input,CancellationToken ct)=>community.Update(user,id,input,ct);
    [HttpPatch("posts/{id:guid}/status")]public Task<CommunityPostDto> Status(Guid id,CommunityStatusInput input,CancellationToken ct)=>community.Status(user,id,input,ct);
    [HttpGet("posts/{id:guid}/comments")]public Task<CommunityPage<CommunityCommentDto>> Comments(Guid id,Guid? parentCommentId,CancellationToken ct,[Range(1,10000)]int page=1,[Range(1,50)]int pageSize=20)=>community.Comments(user,id,parentCommentId,page,pageSize,ct);
    [HttpPost("posts/{id:guid}/comments")]public Task<CommunityCommentDto> Comment(Guid id,CommunityCommentInput input,CancellationToken ct)=>community.Comment(user,id,input,ct);
    [HttpPut("posts/{id:guid}/comments/{commentId:guid}")]public Task<CommunityCommentDto> EditComment(Guid id,Guid commentId,CommunityCommentEdit input,CancellationToken ct)=>community.EditComment(user,id,commentId,input,false,ct);
    [HttpDelete("posts/{id:guid}/comments/{commentId:guid}")]public Task<CommunityCommentDto> ArchiveComment(Guid id,Guid commentId,CancellationToken ct)=>community.EditComment(user,id,commentId,new("",Version()),true,ct);
    [HttpPut("posts/{id:guid}/like")]public Task<CommunityLikeDto> Like(Guid id,CancellationToken ct)=>community.Like(user,id,true,ct);
    [HttpDelete("posts/{id:guid}/like")]public Task<CommunityLikeDto> Unlike(Guid id,CancellationToken ct)=>community.Like(user,id,false,ct);
    [HttpPost("posts/{id:guid}/images"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<CommunityPostDto> Upload(Guid id,[FromForm]IFormFile file,[FromForm]Guid concurrencyVersion,[FromForm]Guid clientRequestId,CancellationToken ct){
        if(file.Length==0||file.Length>LocalFileStorageService.MaxBytes)throw CommunityService.Invalid("Choose a JPEG, PNG or WebP image up to 5 MB.");
        await using var stream=file.OpenReadStream();return await images.Upload(user,id,concurrencyVersion,clientRequestId,stream,ct);
    }
    [HttpGet("posts/{id:guid}/images/{imageId:guid}")]public async Task<IActionResult> Image(Guid id,Guid imageId,CancellationToken ct)=>File(await images.Read(user,id,imageId,ct),"image/jpeg");
    [HttpDelete("posts/{id:guid}/images/{imageId:guid}")]public Task<CommunityPostDto> RemoveImage(Guid id,Guid imageId,CancellationToken ct)=>images.Remove(user,id,imageId,Version(),ct);
    [HttpPut("posts/{id:guid}/images/order")]public Task<CommunityPostDto> Order(Guid id,CommunityImageOrder input,CancellationToken ct)=>images.Reorder(user,id,input,ct);
    [HttpPost("posts/{id:guid}/reports")]public Task<CommunityReportReceipt> Report(Guid id,CommunityReportInput input,CancellationToken ct)=>community.Report(user,id,null,input,ct);
    [HttpPost("posts/{id:guid}/comments/{commentId:guid}/reports")]public Task<CommunityReportReceipt> ReportComment(Guid id,Guid commentId,CommunityReportInput input,CancellationToken ct)=>community.Report(user,id,commentId,input,ct);
}
