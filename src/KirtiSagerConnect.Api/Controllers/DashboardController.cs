using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace KirtiSagerConnect.Api.Controllers;
[ApiController,Route("api/v1/dashboard"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class DashboardController(AppDbContext db,NoticeService notices,PublisherPermissionService permissions,TimeProvider clock,ISessionService sessions,IWebHostEnvironment environment):ActivityControllerBase(sessions,environment)
{
    [HttpGet("summary")]public async Task<object> Summary(CancellationToken ct){
        var now=clock.GetUtcNow();
        var important=await db.SocietyNotices.AsNoTracking().Where(n=>n.ArchivedAt==null&&(n.ExpiresAt==null||n.ExpiresAt>now)&&n.Priority!=NoticePriority.Normal)
            .OrderByDescending(n=>n.Priority).ThenByDescending(n=>n.PublishedAt).ThenBy(n=>n.Id).Select(n=>new{n.Id,n.Title,n.Priority,n.PublishedAt}).FirstOrDefaultAsync(ct);
        var upcoming=await db.SocietyEvents.AsNoTracking().Where(e=>e.Status==EventStatus.Published&&e.StartsAt>now)
            .OrderBy(e=>e.StartsAt).ThenBy(e=>e.Id).Select(e=>new{e.Id,e.Title,e.StartsAt,e.Venue,e.IsOfficial}).FirstOrDefaultAsync(ct);
        return new{unreadNoticeCount=await notices.Unread(UserId,ct),importantNotice=important,upcomingEvent=upcoming,canPublishNotices=await permissions.HasPermission(UserId,ct)};
    }
}
