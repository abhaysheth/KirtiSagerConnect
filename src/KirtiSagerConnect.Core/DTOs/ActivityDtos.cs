using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using KirtiSagerConnect.Core.Entities;
namespace KirtiSagerConnect.Core.DTOs;
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record EventInput(bool IsOfficial,EventCategory Category,[Required,MaxLength(120)]string Title,
    [Required,MaxLength(3000)]string Description,[Required,MaxLength(200)]string Venue,
    DateTimeOffset StartsAt,DateTimeOffset? EndsAt,DateTimeOffset? RsvpDeadline,int? MaximumParticipants,
    CommunityContact ContactPreference,Guid ClientRequestId,Guid? ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record EventStatusInput(EventStatus Status,Guid ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ParticipationInput(ParticipationStatus Status);
public record EventDto(Guid Id,bool IsOfficial,EventCategory Category,string Title,string Description,string Venue,
    DateTimeOffset StartsAt,DateTimeOffset? EndsAt,DateTimeOffset? RsvpDeadline,int? MaximumParticipants,
    CommunityContact ContactPreference,string? ContactNumber,string OrganizerName,EventStatus Status,string Classification,
    bool IsOwner,bool CanManage,bool CanEdit,bool CanParticipate,bool ScheduleLocked,Guid ConcurrencyVersion,
    int GoingCount,int InterestedCount,ParticipationStatus? MyParticipation,IReadOnlyList<CommunityImageDto> Images);
public class EventQuery
{
    [MaxLength(200)]public string? Q{get;set;}
    public EventCategory? Category{get;set;}
    public bool? IsOfficial{get;set;}
    public string Period{get;set;}="upcoming";
    public ParticipationStatus? Participation{get;set;}
    [Range(1,10000)]public int Page{get;set;}=1;
    [Range(1,50)]public int PageSize{get;set;}=12;
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RideInput(RideType ListingType,RideSchedule ScheduleType,
    [Required,MaxLength(200)]string PickupLocation,[Required,MaxLength(200)]string Destination,
    DateOnly? DepartureDate,TimeOnly DepartureTime,int RecurringWeekdays,TimeOnly? ReturnTime,
    int Seats,CostSharing CostSharingPreference,[MaxLength(3000)]string? Description,
    CommunityContact ContactPreference,Guid ClientRequestId,Guid? ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RideStatusInput(RideStatus Status,Guid ConcurrencyVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ActivityVersionInput(Guid ConcurrencyVersion);
public record RideDto(Guid Id,RideType ListingType,RideSchedule ScheduleType,string PickupLocation,string Destination,
    DateOnly? DepartureDate,TimeOnly DepartureTime,int RecurringWeekdays,TimeOnly? ReturnTime,string TimeZoneId,
    int Seats,CostSharing CostSharingPreference,string Description,CommunityContact ContactPreference,string? ContactNumber,
    string OwnerName,RideStatus Status,DateTimeOffset ExpiresAt,DateTimeOffset? NextDeparture,bool IsOwner,Guid ConcurrencyVersion);
public class RideQuery
{
    [MaxLength(200)]public string? Pickup{get;set;}
    [MaxLength(200)]public string? Destination{get;set;}
    public RideType? ListingType{get;set;}
    public RideSchedule? ScheduleType{get;set;}
    public RideStatus? Status{get;set;}
    [Range(1,10000)]public int Page{get;set;}=1;
    [Range(1,50)]public int PageSize{get;set;}=12;
}
