using System.Threading.RateLimiting;
using KirtiSagerConnect.Api.Services;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace KirtiSagerConnect.Api.Controllers;
public abstract class ActivityControllerBase(ISessionService sessions,IWebHostEnvironment environment):Controller
{
    protected Guid UserId {get;private set;}
    private static readonly PartitionedRateLimiter<(string Key,int Limit)> Limits=PartitionedRateLimiter.Create<(string Key,int Limit),string>(x=>RateLimitPartition.GetFixedWindowLimiter(x.Key,_=>new FixedWindowRateLimiterOptions{PermitLimit=x.Limit,Window=TimeSpan.FromHours(1),AutoReplenishment=true,QueueLimit=0}));
    public override async Task OnActionExecutionAsync(ActionExecutingContext context,ActionExecutionDelegate next){
        UserId=await ResidentSession.Require(HttpContext,sessions,environment);
        if(!HttpMethods.IsGet(Request.Method)){
            var path=Request.Path.Value!;var group=path.Contains("/images")?"images":path.EndsWith("/reports")?"reports":path.EndsWith("/participation")?"rsvp":HttpMethods.IsPost(Request.Method)&&!path.EndsWith("/renew")?"create":"write";
            var limit=group switch{"reports"=>10,"rsvp"=>120,"create"=>10,_=>30};
            using var lease=await Limits.AcquireAsync((UserId+":"+GetType().Name+":"+group,limit),1,HttpContext.RequestAborted);
            if(!lease.IsAcquired){Response.Headers.RetryAfter="3600";throw new AppException(429,"RATE_LIMIT","Too many requests. Try again later.");}
        }
        await next();
    }
    protected Guid Version()=>Guid.TryParse(Request.Headers.IfMatch.ToString().Trim('"'),out var value)?value:throw new AppException(400,"INVALID_INPUT","A valid If-Match version is required.");
}
