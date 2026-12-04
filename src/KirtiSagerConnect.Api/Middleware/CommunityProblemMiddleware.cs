using KirtiSagerConnect.Core.Exceptions;
using Microsoft.AspNetCore.Mvc;
namespace KirtiSagerConnect.Api.Middleware;
public sealed class CommunityProblemMiddleware(RequestDelegate next,ILogger<CommunityProblemMiddleware> logger)
{
    public static bool Applies(PathString path)=>new[]{"/api/v1/community","/api/v1/notices","/api/v1/events","/api/v1/carpool","/api/v1/dashboard"}.Any(prefix=>path.StartsWithSegments(prefix));
    public static ProblemDetails Problem(HttpContext context,int status,string code,string detail)=>new(){
        Status=status,Title=status==500?"An unexpected error occurred":"Request failed",Detail=detail,
        Type="about:blank",Instance=context.Request.Path,Extensions={["code"]=code}};
    public async Task InvokeAsync(HttpContext context){
        if(!Applies(context.Request.Path)){await next(context);return;}
        context.Response.Headers.CacheControl="no-store";context.Response.Headers["X-Content-Type-Options"]="nosniff";
        try{await next(context);}
        catch(AppException ex){await Write(context,ex.StatusCode,ex.ErrorCode,ex.Message);}
        catch(BadHttpRequestException ex){await Write(context,ex.StatusCode,"INVALID_REQUEST","Request content is invalid or too large.");}
        catch(OperationCanceledException) when(context.RequestAborted.IsCancellationRequested){}
        catch(Exception ex){logger.LogError("Private request failed ({ExceptionType}). Trace {TraceId}",ex.GetType().Name,context.TraceIdentifier);await Write(context,500,"INTERNAL_SERVER_ERROR","Please try again later.");}
    }
    static Task Write(HttpContext c,int status,string code,string detail){c.Response.StatusCode=status;return c.Response.WriteAsJsonAsync(Problem(c,status,code,detail),options:null,contentType:"application/problem+json",cancellationToken:c.RequestAborted);}
}
