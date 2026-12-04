using KirtiSagerConnect.Api.Controllers;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Core.Exceptions;
namespace KirtiSagerConnect.Api.Services;
public static class ResidentSession
{
    public static async Task<Guid> Require(HttpContext context,ISessionService sessions,IWebHostEnvironment environment){
        var token=context.Request.Cookies[AuthController.SessionCookieName];
        var session=token==null?null:await sessions.ValidateAndTouchSessionAsync(token,context.RequestAborted);
        if(session==null)throw new AppException(401,"UNAUTHORIZED","Sign in to continue.");
        if(!HttpMethods.IsGet(context.Request.Method)&&context.Request.Headers["X-KSC-Request"]!="1")
            throw new AppException(403,"INVALID_REQUEST","Refresh the app before trying again.");
        context.Response.Cookies.Append(AuthController.SessionCookieName,token!,new CookieOptions{Path="/",HttpOnly=true,SameSite=SameSiteMode.Lax,Secure=context.Request.IsHttps||!environment.IsDevelopment(),Expires=session.ExpiresAt});
        return session.UserId;
    }
}
