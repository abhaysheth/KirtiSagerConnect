using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using static KirtiSagerConnect.Infrastructure.Services.CommunityService;
namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class EventService(AppDbContext db,PublisherPermissionService permissions,ActivityLocks locks,TimeProvider clock)
{
    IQueryable<SocietyEvent> Query()=>db.SocietyEvents.Include(x=>x.Organizer).ThenInclude(x=>x.ResidentProfile).Include(x=>x.Participations);
    public async Task<SocietyEvent> Get(Guid user,Guid id,CancellationToken ct){
        var e=await Query().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
        if(e.Status==EventStatus.Archived&&e.OrganizerUserId!=user&&!(e.IsOfficial&&await permissions.HasPermission(user,ct)))throw Missing();
        return e;
    }
    public async Task Authorize(Guid user,SocietyEvent e,CancellationToken ct){
        if(e.IsOfficial){if(!await permissions.HasPermission(user,ct))throw new AppException(403,"PUBLISHER_REQUIRED","Publisher permission is required.");}
        else if(e.OrganizerUserId!=user)throw Missing();
    }
    public void Editable(SocietyEvent e){if(e.Status!=EventStatus.Published||e.StartsAt<=clock.GetUtcNow())throw Conflict("Only upcoming published events can be edited.");}
    public void Audit(SocietyEvent e,Guid user,string action,Guid? old){
        db.EventChangeAudits.Add(new(){EventId=e.Id,ActorUserId=user,Action=action,OccurredAt=clock.GetUtcNow(),OldVersion=old,NewVersion=e.ConcurrencyVersion});
    }
    public async Task SaveChanges(CancellationToken ct){try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){throw Conflict();}}
    async Task<IReadOnlyList<EventDto>> Views(Guid user,IReadOnlyList<SocietyEvent> rows,bool detail,CancellationToken ct){
        var publisher=await permissions.HasPermission(user,ct);var ids=rows.Select(e=>e.Id).ToArray();
        var images=await db.ActivityImages.AsNoTracking().Where(i=>i.EventId!=null&&ids.Contains(i.EventId.Value)).ToListAsync(ct);
        var now=clock.GetUtcNow();
        return rows.Select(e=>{
            var manage=e.IsOfficial?publisher:e.OrganizerUserId==user;
            return new EventDto(e.Id,e.IsOfficial,e.Category,e.Title,detail?e.Description:e.Description[..Math.Min(240,e.Description.Length)],e.Venue,e.StartsAt,e.EndsAt,e.RsvpDeadline,e.MaximumParticipants,
                detail?e.ContactPreference:CommunityContact.None,detail&&e.ContactPreference!=CommunityContact.None?e.Organizer.MobileNumber:null,e.Organizer.ResidentProfile?.FullName??"Resident",
                e.Status,e.StartsAt>now?"Upcoming":e.EndsAt>now?"Ongoing":"Past",e.OrganizerUserId==user,manage&&e.Status!=EventStatus.Archived,
                manage&&e.Status==EventStatus.Published&&e.StartsAt>now,e.Status==EventStatus.Published&&e.StartsAt>now&&(e.RsvpDeadline==null||e.RsvpDeadline>now),e.ScheduleLocked,e.ConcurrencyVersion,
                e.Participations.Count(p=>p.Status==ParticipationStatus.Going),e.Participations.Count(p=>p.Status==ParticipationStatus.Interested),
                e.Participations.FirstOrDefault(p=>p.UserId==user)?.Status,images.Where(i=>i.EventId==e.Id).Select(i=>new CommunityImageDto(i.Id,0,"/api/v1/events/"+e.Id+"/images/"+i.Id)).ToArray());
        }).ToArray();
    }
    public async Task<EventDto> Detail(Guid user,Guid id,CancellationToken ct)=>(await Views(user,[await Get(user,id,ct)],true,ct))[0];
    public async Task<CommunityPage<EventDto>> Browse(Guid user,EventQuery input,string mode,CancellationToken ct){
        if(input.Page is <1 or >10000||input.PageSize is <1 or >50||input.Q?.Length>200||input.Category.HasValue&&!Enum.IsDefined(input.Category.Value)||input.Participation.HasValue&&!Enum.IsDefined(input.Participation.Value))throw Invalid("Invalid event filters.");
        var q=Query().AsNoTracking();var now=clock.GetUtcNow();
        if(mode=="mine")q=q.Where(e=>e.OrganizerUserId==user);
        else if(mode=="manage"){
            if(!await permissions.HasPermission(user,ct))throw new AppException(403,"PUBLISHER_REQUIRED","Publisher permission is required.");
            q=q.Where(e=>e.IsOfficial);
        }else{q=q.Where(e=>e.Status!=EventStatus.Archived);if(mode=="attending"){var status=input.Participation??ParticipationStatus.Going;q=q.Where(e=>e.Participations.Any(p=>p.UserId==user&&p.Status==status));}}
        q=input.Period switch{
            "upcoming"=>q.Where(e=>e.StartsAt>now),"ongoing"=>q.Where(e=>e.StartsAt<=now&&e.EndsAt>now),
            "past"=>q.Where(e=>(e.EndsAt??e.StartsAt)<=now),"all"=>q,_=>throw Invalid("Invalid event period.")};
        if(mode=="list"&&input.Period!="past"&&input.Period!="all")q=q.Where(e=>e.Status==EventStatus.Published);
        if(input.Category.HasValue)q=q.Where(e=>e.Category==input.Category);
        if(input.IsOfficial.HasValue)q=q.Where(e=>e.IsOfficial==input.IsOfficial);
        if(!string.IsNullOrWhiteSpace(input.Q)){var s=input.Q.Trim().ToLowerInvariant();q=q.Where(e=>e.Title.ToLower().Contains(s)||e.Description.ToLower().Contains(s)||e.Venue.ToLower().Contains(s));}
        var count=await q.CountAsync(ct);
        q=input.Period=="past"?q.OrderByDescending(e=>e.StartsAt).ThenBy(e=>e.Id):q.OrderBy(e=>e.StartsAt).ThenBy(e=>e.Id);
        var rows=await q.Skip((input.Page-1)*input.PageSize).Take(input.PageSize).ToListAsync(ct);
        return new(await Views(user,rows,false,ct),count,input.Page,input.PageSize);
    }
    public async Task<EventDto> Save(Guid user,Guid? id,EventInput input,CancellationToken ct){
        Key(input.ClientRequestId);
        input=input with{Title=Text(input.Title,120),Description=Text(input.Description,3000),Venue=Text(input.Venue,200),StartsAt=input.StartsAt.ToUniversalTime(),EndsAt=input.EndsAt?.ToUniversalTime(),RsvpDeadline=input.RsvpDeadline?.ToUniversalTime()};
        if(!Enum.IsDefined(input.Category)||!Enum.IsDefined(input.ContactPreference)||input.MaximumParticipants is <1 or >10000)throw Invalid("Invalid event category, capacity or contact choice.");
        var hash=Hash(input with{ConcurrencyVersion=null});
        await using var tx=await locks.Begin(user,id.HasValue?"event:"+id:"event-create:"+user+":"+input.ClientRequestId,ct);
        SocietyEvent e;
        if(id==null){
            if(input.IsOfficial&&!await permissions.HasPermission(user,ct))throw new AppException(403,"PUBLISHER_REQUIRED","Publisher permission is required for official events.");
            var previous=await db.SocietyEvents.SingleOrDefaultAsync(e=>e.OrganizerUserId==user&&e.ClientRequestId==input.ClientRequestId,ct);
            if(previous!=null){if(previous.RequestHash!=hash)throw Conflict("Retry with the original event details.");return await Detail(user,previous.Id,ct);}
            e=new(){OrganizerUserId=user,IsOfficial=input.IsOfficial,CreatedAt=clock.GetUtcNow(),ClientRequestId=input.ClientRequestId,RequestHash=hash};
            db.SocietyEvents.Add(e);
        }else{
            e=await Get(user,id.Value,ct);await Authorize(user,e,ct);Editable(e);Version(e.ConcurrencyVersion,input.ConcurrencyVersion);
            if(input.IsOfficial!=e.IsOfficial)throw Invalid("The official/resident event type cannot change.");
            if(e.ScheduleLocked&&(input.StartsAt!=e.StartsAt||input.EndsAt!=e.EndsAt||input.Venue!=e.Venue))throw Conflict("Time and venue are locked after a Going RSVP. Cancel and create a replacement event.");
            if(input.MaximumParticipants<e.Participations.Count(p=>p.Status==ParticipationStatus.Going))throw Conflict("Capacity cannot be lower than the number going.");
        }
        if(input.StartsAt<=clock.GetUtcNow()||input.EndsAt<=input.StartsAt||input.RsvpDeadline>input.StartsAt)throw Invalid("Choose a future start, a later end and a deadline no later than the start.");
        var old=id.HasValue?e.ConcurrencyVersion:(Guid?)null;
        e.Category=input.Category;e.Title=input.Title;e.Description=input.Description;e.Venue=input.Venue;e.StartsAt=input.StartsAt;e.EndsAt=input.EndsAt;e.RsvpDeadline=input.RsvpDeadline;e.MaximumParticipants=input.MaximumParticipants;e.ContactPreference=input.ContactPreference;e.UpdatedAt=clock.GetUtcNow();e.ConcurrencyVersion=Guid.NewGuid();
        Audit(e,user,id.HasValue?"Edit":"Create",old);await SaveChanges(ct);if(tx!=null)await tx.CommitAsync(ct);
        return await Detail(user,e.Id,ct);
    }
    public async Task<EventDto> Status(Guid user,Guid id,EventStatusInput input,CancellationToken ct){
        await using var tx=await locks.Begin(user,"event:"+id,ct);var e=await Get(user,id,ct);await Authorize(user,e,ct);Version(e.ConcurrencyVersion,input.ConcurrencyVersion);
        if(e.Status==EventStatus.Archived||input.Status is not (EventStatus.Cancelled or EventStatus.Archived)||input.Status==EventStatus.Cancelled&&e.Status!=EventStatus.Published)throw Conflict("This event cannot make that status change.");
        e.Status=input.Status;if(e.Status==EventStatus.Cancelled)e.CancelledAt=clock.GetUtcNow();else e.ArchivedAt=clock.GetUtcNow();
        e.ConcurrencyVersion=Guid.NewGuid();Audit(e,user,input.Status.ToString(),input.ConcurrencyVersion);await SaveChanges(ct);if(tx!=null)await tx.CommitAsync(ct);return await Detail(user,id,ct);
    }
    public async Task<EventDto> Participate(Guid user,Guid id,ParticipationStatus? status,CancellationToken ct){
        if(status.HasValue&&!Enum.IsDefined(status.Value))throw Invalid("Choose Going or Interested.");
        await using var tx=await locks.Begin(null,"event:"+id,ct);var e=await Get(user,id,ct);
        if(e.Status==EventStatus.Archived)throw Conflict("This event is archived.");
        var existing=e.Participations.SingleOrDefault(p=>p.UserId==user);
        if(status==null){if(existing!=null){db.Remove(existing);e.Participations.Remove(existing);}}
        else{
            if(e.Status!=EventStatus.Published||e.StartsAt<=clock.GetUtcNow()||e.RsvpDeadline<=clock.GetUtcNow())throw Conflict("RSVP is closed for this event.");
            if(status==ParticipationStatus.Going&&existing?.Status!=ParticipationStatus.Going&&e.MaximumParticipants.HasValue&&e.Participations.Count(p=>p.Status==ParticipationStatus.Going)>=e.MaximumParticipants)throw Conflict("This event is full. You can mark Interested.");
            if(existing==null){existing=new(){EventId=id,UserId=user,CreatedAt=clock.GetUtcNow()};db.SocietyEventParticipations.Add(existing);}
            existing.Status=status.Value;existing.UpdatedAt=clock.GetUtcNow();
            if(status==ParticipationStatus.Going&&!e.ScheduleLocked){e.ScheduleLocked=true;e.ConcurrencyVersion=Guid.NewGuid();}
        }
        await SaveChanges(ct);if(tx!=null)await tx.CommitAsync(ct);return await Detail(user,id,ct);
    }
}
