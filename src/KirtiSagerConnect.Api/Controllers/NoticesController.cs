using System.Threading.RateLimiting;
using KirtiSagerConnect.Api.Services;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KirtiSagerConnect.Api.Controllers;

[ApiController, Route("api/v1/notices"), ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class NoticesController(NoticeService notices, ActivityImageService images, ISessionService sessions, IWebHostEnvironment environment) : Controller
{
    private Guid user;
    private static readonly PartitionedRateLimiter<(string Key,int Limit)> Limits = PartitionedRateLimiter.Create<(string Key,int Limit),string>(x => RateLimitPartition.GetFixedWindowLimiter(x.Key,_ => new FixedWindowRateLimiterOptions { PermitLimit=x.Limit,Window=TimeSpan.FromHours(1),AutoReplenishment=true,QueueLimit=0 }));
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        user=await ResidentSession.Require(HttpContext,sessions,environment);
        if(!HttpMethods.IsGet(Request.Method))
        {
            var read=Request.Path.Value!.EndsWith("/read");
            var create=HttpMethods.IsPost(Request.Method);
            var group=read?"read":create?"create":"write";
            using var lease=await Limits.AcquireAsync((user+":"+group,read?300:create?10:30),1,HttpContext.RequestAborted);
            if(!lease.IsAcquired){Response.Headers.RetryAfter="3600";throw new AppException(429,"RATE_LIMIT","Too many requests. Try again later.");}
        }
        await next();
    }
    [HttpGet] public Task<CommunityPage<NoticeDto>> Browse([FromQuery]NoticeQuery query,CancellationToken ct)=>notices.Browse(user,query,false,ct);
    Guid Version()=>Guid.TryParse(Request.Headers.IfMatch.ToString().Trim('"'),out var version)?version:throw CommunityService.Invalid("A valid If-Match version is required.");
    [HttpGet("{id:guid}/images")] public Task<IReadOnlyList<CommunityImageDto>> ImageList(Guid id,CancellationToken ct)=>images.List(user,id,false,ct);
    [HttpGet("{id:guid}/images/{imageId:guid}")] public async Task<IActionResult> Image(Guid id,Guid imageId,CancellationToken ct)=>File(await images.Read(user,id,false,imageId,ct),"image/jpeg");
    [HttpPost("{id:guid}/images"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<object> Upload(Guid id,[FromForm]IFormFile file,[FromForm]Guid concurrencyVersion,[FromForm]Guid clientRequestId,CancellationToken ct){await using var stream=file.OpenReadStream();return await images.Upload(user,id,false,concurrencyVersion,clientRequestId,stream,ct);}
    [HttpDelete("{id:guid}/images/{imageId:guid}")] public Task<object> Remove(Guid id,Guid imageId,CancellationToken ct)=>images.Remove(user,id,false,imageId,Version(),ct);
    [HttpPut("{id:guid}/images/order")] public Task<object> Order(Guid id,CommunityImageOrder input,CancellationToken ct)=>images.Reorder(user,id,input,ct);
    [HttpGet("manage")] public Task<CommunityPage<NoticeDto>> Manage([FromQuery]NoticeQuery query,CancellationToken ct)=>notices.Browse(user,query,true,ct);
    [HttpGet("unread-count")] public async Task<object> Unread(CancellationToken ct)=>new {count=await notices.Unread(user,ct)};
    [HttpGet("{id:guid}")] public Task<NoticeDto> Detail(Guid id,CancellationToken ct)=>notices.Detail(user,id,ct);
    [HttpPost] public async Task<IActionResult> Create(NoticeInput input,CancellationToken ct){var notice=await notices.Save(user,null,input,ct);return CreatedAtAction(nameof(Detail),new{id=notice.Id},notice);}
    [HttpPut("{id:guid}")] public Task<NoticeDto> Edit(Guid id,NoticeInput input,CancellationToken ct)=>notices.Save(user,id,input,ct);
    [HttpPatch("{id:guid}/status")] public Task<NoticeDto> Archive(Guid id,NoticeArchiveInput input,CancellationToken ct)=>notices.Archive(user,id,input.ConcurrencyVersion,ct);
    [HttpPut("{id:guid}/read")] public async Task<object> Read(Guid id,CancellationToken ct)=>new{unreadCount=await notices.MarkRead(user,id,ct)};
}
