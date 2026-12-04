using System.Threading.RateLimiting;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KirtiSagerConnect.Api.Controllers;

[ApiController,Route("api/v1/marketplace"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class MarketplaceController(MarketplaceService listings,MarketplaceImageService images,ISessionService sessions,IWebHostEnvironment environment) : Controller
{
    private Guid resident;
    static readonly PartitionedRateLimiter<string> Limits=PartitionedRateLimiter.Create<string,string>(key=>
        RateLimitPartition.GetFixedWindowLimiter(key,_=>new FixedWindowRateLimiterOptions {PermitLimit=30,Window=TimeSpan.FromHours(1),AutoReplenishment=true,QueueLimit=0}));
    public override async Task OnActionExecutionAsync(ActionExecutingContext context,ActionExecutionDelegate next) {
        var token=Request.Cookies[AuthController.SessionCookieName];
        var session=token==null?null:await sessions.ValidateAndTouchSessionAsync(token,HttpContext.RequestAborted);
        if(session==null) throw new AppException(401,"UNAUTHORIZED","Sign in to access Marketplace.");
        resident=session.UserId;
        if(!HttpMethods.IsGet(Request.Method) && Request.Headers["X-KSC-Request"]!="1")
            throw new AppException(403,"INVALID_REQUEST","Refresh the app before trying again.");
        if(HttpMethods.IsPost(Request.Method) && (Request.Path.Value!.EndsWith("/listings") || Request.Path.Value.EndsWith("/images"))) {
            using var lease=await Limits.AcquireAsync(resident+ (Request.Path.Value.EndsWith("/images")?":images":":create"),1,HttpContext.RequestAborted);
            if(!lease.IsAcquired) { Response.Headers.RetryAfter="3600"; throw new AppException(429,"RATE_LIMIT","Too many submissions. Please try again later."); }
        }
        Response.Cookies.Append(AuthController.SessionCookieName,token!,new CookieOptions {Path="/",HttpOnly=true,SameSite=SameSiteMode.Lax,Secure=Request.IsHttps||!environment.IsDevelopment(),Expires=session.ExpiresAt});
        await next();
    }
    [HttpGet("categories")] public Task<List<MarketplaceCategory>> Categories(CancellationToken ct)=>listings.Categories(ct);
    [HttpGet("listings")] public Task<MarketplacePage> Browse([FromQuery] MarketplaceQuery query,CancellationToken ct)=>listings.Browse(resident,query,false,ct);
    [HttpGet("listings/mine")] public Task<MarketplacePage> Mine([FromQuery] MarketplaceQuery query,CancellationToken ct)=>listings.Browse(resident,query,true,ct);
    [HttpGet("listings/{id:guid}")] public async Task<MarketplaceDto> Detail(Guid id,CancellationToken ct)=>listings.View(await listings.Get(resident,id,false,ct),resident);
    [HttpPost("listings")] public async Task<IActionResult> Create(MarketplaceInput input,CancellationToken ct) {
        var item=await listings.Create(resident,input,ct); return CreatedAtAction(nameof(Detail),new {id=item.Id},item);
    }
    [HttpPut("listings/{id:guid}")] public Task<MarketplaceDto> Update(Guid id,MarketplaceInput input,CancellationToken ct)=>listings.Update(resident,id,input,ct);
    [HttpPatch("listings/{id:guid}/status")] public Task<MarketplaceDto> Status(Guid id,MarketplaceStatusInput input,CancellationToken ct)=>listings.Status(resident,id,input,false,ct);
    [HttpPost("listings/{id:guid}/renew")] public Task<MarketplaceDto> Renew(Guid id,MarketplaceVersionInput input,CancellationToken ct)=>listings.Status(resident,id,new(MarketplaceStatus.Active,input.Version),true,ct);
    [HttpPost("listings/{id:guid}/images"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<MarketplaceDto> Upload(Guid id,[FromForm] IFormFile file,[FromForm] Guid version,CancellationToken ct) {
        if(file.Length==0 || file.Length>LocalFileStorageService.MaxBytes) throw MarketplaceService.Invalid("Choose an image up to 5 MB.");
        await using var stream=file.OpenReadStream(); return await images.Upload(resident,id,version,stream,ct);
    }
    [HttpDelete("listings/{id:guid}/images/{imageId:guid}")] public Task<MarketplaceDto> Remove(Guid id,Guid imageId,[FromQuery] Guid version,CancellationToken ct)=>images.Remove(resident,id,imageId,version,ct);
    [HttpPut("listings/{id:guid}/images/order")] public Task<MarketplaceDto> Order(Guid id,MarketplaceImageOrder input,CancellationToken ct)=>images.Reorder(resident,id,input,ct);
    [HttpGet("listings/{id:guid}/images/{imageId:guid}")] public async Task<IActionResult> Image(Guid id,Guid imageId,CancellationToken ct)=>File(await images.Read(resident,id,imageId,ct),"image/jpeg");
}
