using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using static KirtiSagerConnect.Infrastructure.Services.CommunityService;
namespace KirtiSagerConnect.Infrastructure.Services;
public sealed class CarpoolService(AppDbContext db,ActivityLocks locks,TimeProvider clock,IConfiguration config)
{
    static readonly TimeZoneInfo Zone=TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
    public static DateTimeOffset Instant(DateOnly day,TimeOnly time)=>new(TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time),Zone),TimeSpan.Zero);
    public RideStatus Effective(CarpoolListing r)=>r.Status==RideStatus.Active&&r.ExpiresAt<=clock.GetUtcNow()?RideStatus.Expired:r.Status;
    public DateTimeOffset? Next(CarpoolListing r){
        if(Effective(r)!=RideStatus.Active)return null;
        if(r.ScheduleType==RideSchedule.OneTime)return Instant(r.DepartureDate!.Value,r.DepartureTime);
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(),Zone).DateTime);
        for(int i=0;i<8;i++){var day=today.AddDays(i);var instant=Instant(day,r.DepartureTime);if((r.RecurringWeekdays&(1<<(int)day.DayOfWeek))!=0&&instant>clock.GetUtcNow()&&instant<r.ExpiresAt)return instant;}
        return null;
    }
    public async Task<CarpoolListing> Get(Guid user,Guid id,CancellationToken ct){
        var r=await db.CarpoolListings.Include(x=>x.Owner).ThenInclude(x=>x.ResidentProfile).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
        if(r.OwnerUserId!=user&&Effective(r)!=RideStatus.Active)throw Missing();return r;
    }
    public RideDto View(Guid user,CarpoolListing r,bool detail)=>new(r.Id,r.ListingType,r.ScheduleType,r.PickupLocation,r.Destination,r.DepartureDate,r.DepartureTime,r.RecurringWeekdays,r.ReturnTime,r.TimeZoneId,r.Seats,r.CostSharingPreference,
        detail?r.Description:r.Description[..Math.Min(r.Description.Length,240)],detail?r.ContactPreference:CommunityContact.None,detail?r.Owner.MobileNumber:null,r.Owner.ResidentProfile?.FullName??"Resident",Effective(r),r.ExpiresAt,Next(r),r.OwnerUserId==user,r.ConcurrencyVersion);
    public async Task<RideDto> Detail(Guid user,Guid id,CancellationToken ct)=>View(user,await Get(user,id,ct),true);
    public async Task<CommunityPage<RideDto>> Browse(Guid user,RideQuery input,bool mine,CancellationToken ct){
        if(input.Page is <1 or >10000||input.PageSize is <1 or >50||input.Pickup?.Length>200||input.Destination?.Length>200||input.ListingType.HasValue&&!Enum.IsDefined(input.ListingType.Value)||input.ScheduleType.HasValue&&!Enum.IsDefined(input.ScheduleType.Value)||input.Status.HasValue&&!Enum.IsDefined(input.Status.Value))throw Invalid("Invalid carpool filters.");
        var now=clock.GetUtcNow();var q=db.CarpoolListings.AsNoTracking().Include(x=>x.Owner).ThenInclude(x=>x.ResidentProfile).AsQueryable();
        q=mine?q.Where(r=>r.OwnerUserId==user):q.Where(r=>r.Status==RideStatus.Active&&r.ExpiresAt>now);
        if(input.ListingType.HasValue)q=q.Where(r=>r.ListingType==input.ListingType);
        if(input.ScheduleType.HasValue)q=q.Where(r=>r.ScheduleType==input.ScheduleType);
        if(input.Status.HasValue){var s=input.Status.Value;q=s==RideStatus.Expired?q.Where(r=>r.Status==RideStatus.Expired||r.Status==RideStatus.Active&&r.ExpiresAt<=now):s==RideStatus.Active?q.Where(r=>r.Status==s&&r.ExpiresAt>now):q.Where(r=>r.Status==s);}
        if(!string.IsNullOrWhiteSpace(input.Pickup)){var s=input.Pickup.Trim().ToLowerInvariant();q=q.Where(r=>r.PickupLocation.ToLower().Contains(s));}
        if(!string.IsNullOrWhiteSpace(input.Destination)){var s=input.Destination.Trim().ToLowerInvariant();q=q.Where(r=>r.Destination.ToLower().Contains(s));}
        var count=await q.CountAsync(ct);
        var localNow=TimeZoneInfo.ConvertTime(now,Zone);var today=DateOnly.FromDateTime(localNow.DateTime);var time=TimeOnly.FromDateTime(localNow.DateTime);
        var d1=today.AddDays(1);var d2=today.AddDays(2);var d3=today.AddDays(3);var d4=today.AddDays(4);var d5=today.AddDays(5);var d6=today.AddDays(6);var d7=today.AddDays(7);
        var m0=1<<(int)today.DayOfWeek;var m1=1<<(int)d1.DayOfWeek;var m2=1<<(int)d2.DayOfWeek;var m3=1<<(int)d3.DayOfWeek;var m4=1<<(int)d4.DayOfWeek;var m5=1<<(int)d5.DayOfWeek;var m6=1<<(int)d6.DayOfWeek;
        q=mine?q.OrderByDescending(r=>r.CreatedAt).ThenBy(r=>r.Id):q.OrderBy(r=>r.ScheduleType==RideSchedule.OneTime?r.DepartureDate:
            (r.RecurringWeekdays&m0)!=0&&r.DepartureTime>time?today:(r.RecurringWeekdays&m1)!=0?d1:(r.RecurringWeekdays&m2)!=0?d2:(r.RecurringWeekdays&m3)!=0?d3:(r.RecurringWeekdays&m4)!=0?d4:(r.RecurringWeekdays&m5)!=0?d5:(r.RecurringWeekdays&m6)!=0?d6:d7).ThenBy(r=>r.DepartureTime).ThenBy(r=>r.Id);
        var rows=await q.Skip((input.Page-1)*input.PageSize).Take(input.PageSize).ToListAsync(ct);
        return new(rows.Select(r=>View(user,r,false)).ToArray(),count,input.Page,input.PageSize);
    }
    DateTimeOffset RecurringExpiry()=>clock.GetUtcNow().AddDays(Math.Clamp(int.TryParse(config["Carpool:ExpiryDays"],out var days)?days:30,1,365));
    public async Task<RideDto> Save(Guid user,Guid? id,RideInput input,CancellationToken ct){
        Key(input.ClientRequestId);input=input with{PickupLocation=Text(input.PickupLocation,200),Destination=Text(input.Destination,200),Description=input.Description?.Trim()??""};
        if(!Enum.IsDefined(input.ListingType)||!Enum.IsDefined(input.ScheduleType)||!Enum.IsDefined(input.CostSharingPreference)||input.ContactPreference is not (CommunityContact.Call or CommunityContact.WhatsApp or CommunityContact.Both)||input.Seats is <1 or >8||input.Description.Length>3000)throw Invalid("Choose valid ride details, 1–8 seats and a contact-sharing method.");
        if(input.ReturnTime<=input.DepartureTime)throw Invalid("Return time must be later on the same day.");
        if(input.ScheduleType==RideSchedule.OneTime?(input.DepartureDate==null||input.RecurringWeekdays!=0):(input.DepartureDate!=null||input.RecurringWeekdays is <1 or >127))throw Invalid("Select a departure date or recurring weekdays, as appropriate.");
        var hash=Hash(input with{ConcurrencyVersion=null});
        await using var tx=await locks.Begin(user,id.HasValue?"ride:"+id:"ride-create:"+user+":"+input.ClientRequestId,ct);
        CarpoolListing r;
        if(id==null){
            var previous=await db.CarpoolListings.SingleOrDefaultAsync(r=>r.OwnerUserId==user&&r.ClientRequestId==input.ClientRequestId,ct);
            if(previous!=null){if(previous.RequestHash!=hash)throw Conflict("Retry the original ride details.");return await Detail(user,previous.Id,ct);}
            r=new(){OwnerUserId=user,CreatedAt=clock.GetUtcNow(),ExpiresAt=RecurringExpiry(),ClientRequestId=input.ClientRequestId,RequestHash=hash};db.CarpoolListings.Add(r);
        }else{r=await Get(user,id.Value,ct);if(r.OwnerUserId!=user)throw Missing();Version(r.ConcurrencyVersion,input.ConcurrencyVersion);if(Effective(r)!=RideStatus.Active)throw Conflict("Only active rides can be edited.");}
        if(input.ScheduleType==RideSchedule.OneTime){var departure=Instant(input.DepartureDate!.Value,input.DepartureTime);if(departure<=clock.GetUtcNow())throw Invalid("Departure must be in the future.");r.ExpiresAt=departure;}
        else if(r.ScheduleType==RideSchedule.OneTime)r.ExpiresAt=RecurringExpiry();
        r.ListingType=input.ListingType;r.ScheduleType=input.ScheduleType;r.PickupLocation=input.PickupLocation;r.Destination=input.Destination;r.DepartureDate=input.DepartureDate;r.DepartureTime=input.DepartureTime;r.RecurringWeekdays=input.RecurringWeekdays;r.ReturnTime=input.ReturnTime;r.Seats=input.Seats;r.CostSharingPreference=input.CostSharingPreference;r.Description=input.Description;r.ContactPreference=input.ContactPreference;r.UpdatedAt=clock.GetUtcNow();r.ConcurrencyVersion=Guid.NewGuid();
        await SaveChanges(ct);if(tx!=null)await tx.CommitAsync(ct);return await Detail(user,r.Id,ct);
    }
    async Task SaveChanges(CancellationToken ct){try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){throw Conflict();}}
    public async Task<RideDto> Status(Guid user,Guid id,RideStatusInput input,bool renew,CancellationToken ct){
        await using var tx=await locks.Begin(user,"ride:"+id,ct);var r=await Get(user,id,ct);if(r.OwnerUserId!=user)throw Missing();Version(r.ConcurrencyVersion,input.ConcurrencyVersion);
        if(renew){if(r.ScheduleType!=RideSchedule.Recurring||Effective(r)!=RideStatus.Expired)throw Conflict("Only expired recurring rides can be renewed.");r.Status=RideStatus.Active;r.ExpiresAt=RecurringExpiry();}
        else{if(r.Status==RideStatus.Archived||input.Status is not (RideStatus.Closed or RideStatus.Archived)||input.Status==RideStatus.Closed&&Effective(r)!=RideStatus.Active)throw Conflict("This ride cannot make that status change.");r.Status=input.Status;}
        r.UpdatedAt=clock.GetUtcNow();r.ConcurrencyVersion=Guid.NewGuid();await SaveChanges(ct);if(tx!=null)await tx.CommitAsync(ct);return await Detail(user,id,ct);
    }
}
