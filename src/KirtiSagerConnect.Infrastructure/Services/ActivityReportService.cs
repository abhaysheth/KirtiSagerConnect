using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using static KirtiSagerConnect.Infrastructure.Services.CommunityService;
namespace KirtiSagerConnect.Infrastructure.Services;
public sealed class ActivityReportService(AppDbContext db,EventService events,CarpoolService rides,ActivityLocks locks,TimeProvider clock)
{
    public async Task<CommunityReportReceipt> Report(Guid user,Guid id,bool isEvent,CommunityReportInput input,CancellationToken ct){
        if(!Enum.IsDefined(input.Reason)||input.Description?.Length>1000)throw Invalid("Choose a report reason; details must be at most 1000 characters.");
        await using var tx=await locks.Begin(null,(isEvent?"event:":"ride:")+id,ct);
        if(isEvent){var e=await events.Get(user,id,ct);if(e.IsOfficial||e.Status==EventStatus.Archived)throw Invalid("This report action is for visible resident-organized events.");}else await rides.Get(user,id,ct);
        var previous=await db.ResidentActivityReports.SingleOrDefaultAsync(r=>r.ReporterUserId==user&&(isEvent?r.EventId==id:r.CarpoolListingId==id),ct);
        if(previous==null){previous=new(){ReporterUserId=user,EventId=isEvent?id:null,CarpoolListingId=isEvent?null:id,Reason=input.Reason,Description=input.Description?.Trim(),CreatedAt=clock.GetUtcNow()};db.ResidentActivityReports.Add(previous);await db.SaveChangesAsync(ct);}
        if(tx!=null)await tx.CommitAsync(ct);return new(previous.Id,"Report received for private review.");
    }
}
