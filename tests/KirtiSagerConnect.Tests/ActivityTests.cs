using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
namespace KirtiSagerConnect.Tests;
public sealed class ActivityTests
{
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){Converters={new JsonStringEnumConverter()}};
    internal static async Task<T> Read<T>(HttpResponseMessage r){Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return (await r.Content.ReadFromJsonAsync<T>(Json))!;}
    internal static EventInput Event(KirtiSagerWebAppFactory f,bool official=false,int? capacity=null)=>new(official,EventCategory.SocialGathering,"Neighbour gathering","Synthetic society event","Community hall",f.TimeProvider.GetUtcNow().AddDays(2),f.TimeProvider.GetUtcNow().AddDays(2).AddHours(2),null,capacity,CommunityContact.None,Guid.NewGuid(),null);
    internal static RideInput Ride(bool recurring=true)=>new(RideType.OfferRide,recurring?RideSchedule.Recurring:RideSchedule.OneTime,"Society gate","City centre",recurring?null:DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),new TimeOnly(9,30),recurring?62:0,new TimeOnly(18,0),2,CostSharing.DiscussWithOwner,"Synthetic ride",CommunityContact.Call,Guid.NewGuid(),null);
    internal static async Task<Guid> Grant(KirtiSagerWebAppFactory f,string phone,bool grant=true){
        using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var id=await db.Users.Where(u=>u.MobileNumber==phone).Select(u=>u.Id).SingleAsync();
        await new PublisherPermissionService(db,f.TimeProvider).Change(id,grant,"synthetic-operator","Acceptance test");return id;
    }
    [Fact] public async Task EventOwnershipPrivacyCapacityAndLifecycle(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550401");using var b=await CommunityTests.Resident(f,"+12025550402");
        var input=Event(f,capacity:1);var e=await Read<EventDto>(await a.PostAsJsonAsync("/api/v1/events",input,Json));
        Assert.Null(e.ContactNumber);Assert.Equal(0,e.GoingCount);
        Assert.Equal(e.Id,(await Read<EventDto>(await a.PostAsJsonAsync("/api/v1/events",input,Json))).Id);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync("/api/v1/events",input with{Title="Changed"},Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await b.PutAsJsonAsync("/api/v1/events/"+e.Id,input with{ConcurrencyVersion=e.ConcurrencyVersion},Json)).StatusCode);
        e=await Read<EventDto>(await b.PutAsJsonAsync("/api/v1/events/"+e.Id+"/participation",new ParticipationInput(ParticipationStatus.Going),Json));Assert.Equal(1,e.GoingCount);Assert.True(e.ScheduleLocked);
        e=await Read<EventDto>(await b.PutAsJsonAsync("/api/v1/events/"+e.Id+"/participation",new ParticipationInput(ParticipationStatus.Going),Json));Assert.Equal(1,e.GoingCount);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PutAsJsonAsync("/api/v1/events/"+e.Id+"/participation",new ParticipationInput(ParticipationStatus.Going),Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await a.PutAsJsonAsync("/api/v1/events/"+e.Id,input with{Venue="Moved",ConcurrencyVersion=e.ConcurrencyVersion},Json)).StatusCode);
        e=await Read<EventDto>(await a.PutAsJsonAsync("/api/v1/events/"+e.Id+"/participation",new ParticipationInput(ParticipationStatus.Interested),Json));Assert.Equal(1,e.InterestedCount);
        await Read<EventDto>(await b.DeleteAsync("/api/v1/events/"+e.Id+"/participation"));
        e=await Read<EventDto>(await a.PutAsJsonAsync("/api/v1/events/"+e.Id,input with{ContactPreference=CommunityContact.Both,ConcurrencyVersion=e.ConcurrencyVersion},Json));Assert.Equal("+12025550401",e.ContactNumber);
        var list=await a.GetFromJsonAsync<CommunityPage<EventDto>>("/api/v1/events",Json);Assert.Null(Assert.Single(list!.Items).ContactNumber);
        e=await Read<EventDto>(await a.PatchAsJsonAsync("/api/v1/events/"+e.Id+"/status",new EventStatusInput(EventStatus.Cancelled,e.ConcurrencyVersion),Json));
        Assert.Equal(HttpStatusCode.Conflict,(await b.PutAsJsonAsync("/api/v1/events/"+e.Id+"/participation",new ParticipationInput(ParticipationStatus.Going),Json)).StatusCode);
        e=await Read<EventDto>(await a.PatchAsJsonAsync("/api/v1/events/"+e.Id+"/status",new EventStatusInput(EventStatus.Archived,e.ConcurrencyVersion),Json));
        Assert.Equal(HttpStatusCode.NotFound,(await b.GetAsync("/api/v1/events/"+e.Id)).StatusCode);
    }
    [Fact]public async Task OfficialPermissionsAndForgedFieldsAreRejected(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550403");using var b=await CommunityTests.Resident(f,"+12025550404");
        var input=Event(f,true);
        Assert.Equal(HttpStatusCode.Forbidden,(await a.PostAsJsonAsync("/api/v1/events",input,Json)).StatusCode);
        await Grant(f,"+12025550403");var e=await Read<EventDto>(await a.PostAsJsonAsync("/api/v1/events",input,Json));
        await Grant(f,"+12025550403",false);
        Assert.Equal(HttpStatusCode.Forbidden,(await a.PatchAsJsonAsync("/api/v1/events/"+e.Id+"/status",new EventStatusInput(EventStatus.Cancelled,e.ConcurrencyVersion),Json)).StatusCode);
        await Grant(f,"+12025550404");
        e=await Read<EventDto>(await b.PutAsJsonAsync("/api/v1/events/"+e.Id,input with{Title="Updated by publisher",ConcurrencyVersion=e.ConcurrencyVersion},Json));
        Assert.Equal("Updated by publisher",e.Title);
        Assert.Equal(HttpStatusCode.BadRequest,(await b.PutAsJsonAsync("/api/v1/events/"+e.Id,input with{IsOfficial=false,ConcurrencyVersion=e.ConcurrencyVersion},Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsJsonAsync("/api/v1/events",new{ownerUserId=Guid.NewGuid(),roles=new[]{"NoticePublisher"}})).StatusCode);
        using var anonymous=f.CreateClient();Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("/api/v1/dashboard/summary")).StatusCode);
        a.DefaultRequestHeaders.Remove("X-KSC-Request");Assert.Equal(HttpStatusCode.Forbidden,(await a.PostAsJsonAsync("/api/v1/events",Event(f),Json)).StatusCode);
    }
    [Fact]public async Task EventDatesDeadlineAndFilters(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550405");
        var input=Event(f);Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsJsonAsync("/api/v1/events",input with{EndsAt=input.StartsAt},Json)).StatusCode);
        var e=await Read<EventDto>(await a.PostAsJsonAsync("/api/v1/events",input with{RsvpDeadline=f.TimeProvider.GetUtcNow().AddHours(1)},Json));
        f.TimeProvider.Advance(TimeSpan.FromHours(2));
        Assert.Equal(HttpStatusCode.Conflict,(await a.PutAsJsonAsync("/api/v1/events/"+e.Id+"/participation",new ParticipationInput(ParticipationStatus.Going),Json)).StatusCode);
        Assert.Empty((await a.GetFromJsonAsync<CommunityPage<EventDto>>("/api/v1/events?q=absent",Json))!.Items);
        f.TimeProvider.Advance(TimeSpan.FromDays(3));Assert.Single((await a.GetFromJsonAsync<CommunityPage<EventDto>>("/api/v1/events?period=past",Json))!.Items);
    }
    [Theory][InlineData(RideType.OfferRide)][InlineData(RideType.NeedRide)]
    public async Task RideConsentSchedulesExpiryRenewalAndOwnership(RideType type){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550406");using var b=await CommunityTests.Resident(f,"+12025550407");
        var input=Ride() with{ListingType=type};
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsJsonAsync("/api/v1/carpool/listings",input with{ContactPreference=CommunityContact.None},Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsJsonAsync("/api/v1/carpool/listings",input with{RecurringWeekdays=0},Json)).StatusCode);
        var r=await Read<RideDto>(await a.PostAsJsonAsync("/api/v1/carpool/listings",input,Json));Assert.Equal("Asia/Kolkata",r.TimeZoneId);Assert.NotNull(r.NextDeparture);
        Assert.Equal(r.Id,(await Read<RideDto>(await a.PostAsJsonAsync("/api/v1/carpool/listings",input,Json))).Id);
        Assert.Equal(HttpStatusCode.NotFound,(await b.PutAsJsonAsync("/api/v1/carpool/listings/"+r.Id,input with{ConcurrencyVersion=r.ConcurrencyVersion},Json)).StatusCode);
        Assert.Null(Assert.Single((await b.GetFromJsonAsync<CommunityPage<RideDto>>("/api/v1/carpool/listings?pickup=gate",Json))!.Items).ContactNumber);
        f.TimeProvider.Advance(TimeSpan.FromDays(31));using var renewedSession=await CommunityTests.Resident(f,"+12025550408");
        // Services use a controllable clock; renew the original session via login after its expiry.
        using(var scope=f.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();await db.AuthenticationSessions.ForEachAsync(s=>s.ExpiresAt=f.TimeProvider.GetUtcNow().AddDays(1));await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.NotFound,(await b.GetAsync("/api/v1/carpool/listings/"+r.Id)).StatusCode);
        r=await Read<RideDto>(await a.PostAsJsonAsync("/api/v1/carpool/listings/"+r.Id+"/renew",new ActivityVersionInput(r.ConcurrencyVersion),Json));Assert.Equal(RideStatus.Active,r.Status);
        r=await Read<RideDto>(await a.PatchAsJsonAsync("/api/v1/carpool/listings/"+r.Id+"/status",new RideStatusInput(RideStatus.Closed,r.ConcurrencyVersion),Json));
        Assert.Equal(HttpStatusCode.Conflict,(await a.PostAsJsonAsync("/api/v1/carpool/listings/"+r.Id+"/renew",new ActivityVersionInput(r.ConcurrencyVersion),Json)).StatusCode);
    }
    [Fact]public async Task OneTimeRideAndLocalTimeValidation(){
        using var f=new KirtiSagerWebAppFactory();f.SeedRoles();using var a=await CommunityTests.Resident(f,"+12025550409");
        var input=Ride(false);var r=await Read<RideDto>(await a.PostAsJsonAsync("/api/v1/carpool/listings",input,Json));
        Assert.Equal(CarpoolService.Instant(input.DepartureDate!.Value,input.DepartureTime),r.ExpiresAt);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsJsonAsync("/api/v1/carpool/listings",input with{ClientRequestId=Guid.NewGuid(),ReturnTime=new TimeOnly(8,0)},Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsJsonAsync("/api/v1/carpool/listings",input with{ClientRequestId=Guid.NewGuid(),DepartureDate=DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1))},Json)).StatusCode);
    }
}
