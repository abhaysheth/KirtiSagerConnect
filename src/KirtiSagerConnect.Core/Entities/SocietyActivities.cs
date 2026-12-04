namespace KirtiSagerConnect.Core.Entities;
public enum EventCategory { Festival=1, Sports, Cultural, SocialGathering, SocietyMeeting, KidsActivities, HealthAndWellness, Other }
public enum EventStatus { Published=1, Cancelled, Archived }
public enum ParticipationStatus { Interested=1, Going }
public enum RideType { OfferRide=1, NeedRide }
public enum RideSchedule { OneTime=1, Recurring }
public enum RideStatus { Active=1, Closed, Expired, Archived }
public enum CostSharing { NotSpecified=1, NoContribution, DiscussWithOwner }

public sealed class SocietyEvent
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid OrganizerUserId {get;set;}
    public User Organizer {get;set;}=null!;
    public bool IsOfficial {get;set;}
    public EventCategory Category {get;set;}
    public string Title {get;set;}="";
    public string Description {get;set;}="";
    public string Venue {get;set;}="";
    public DateTimeOffset StartsAt {get;set;}
    public DateTimeOffset? EndsAt {get;set;}
    public DateTimeOffset? RsvpDeadline {get;set;}
    public int? MaximumParticipants {get;set;}
    public bool ScheduleLocked {get;set;}
    public CommunityContact ContactPreference {get;set;}
    public EventStatus Status {get;set;}=EventStatus.Published;
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset UpdatedAt {get;set;}
    public DateTimeOffset? CancelledAt {get;set;}
    public DateTimeOffset? ArchivedAt {get;set;}
    public Guid ConcurrencyVersion {get;set;}=Guid.NewGuid();
    public Guid ClientRequestId {get;set;}
    public string RequestHash {get;set;}="";
    public ICollection<SocietyEventParticipation> Participations {get;set;}=[];
}
public sealed class SocietyEventParticipation
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid EventId {get;set;}
    public SocietyEvent Event {get;set;}=null!;
    public Guid UserId {get;set;}
    public ParticipationStatus Status {get;set;}
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset UpdatedAt {get;set;}
}
public sealed class EventChangeAudit
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid EventId {get;set;}
    public Guid ActorUserId {get;set;}
    public string Action {get;set;}="";
    public DateTimeOffset OccurredAt {get;set;}
    public Guid? OldVersion {get;set;}
    public Guid NewVersion {get;set;}
}
public sealed class CarpoolListing
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid OwnerUserId {get;set;}
    public User Owner {get;set;}=null!;
    public RideType ListingType {get;set;}
    public RideSchedule ScheduleType {get;set;}
    public string PickupLocation {get;set;}="";
    public string Destination {get;set;}="";
    public DateOnly? DepartureDate {get;set;}
    public TimeOnly DepartureTime {get;set;}
    public int RecurringWeekdays {get;set;}
    public string TimeZoneId {get;set;}="Asia/Kolkata";
    public TimeOnly? ReturnTime {get;set;}
    public int Seats {get;set;}
    public CostSharing CostSharingPreference {get;set;}
    public string Description {get;set;}="";
    public CommunityContact ContactPreference {get;set;}
    public RideStatus Status {get;set;}=RideStatus.Active;
    public DateTimeOffset ExpiresAt {get;set;}
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset UpdatedAt {get;set;}
    public Guid ConcurrencyVersion {get;set;}=Guid.NewGuid();
    public Guid ClientRequestId {get;set;}
    public string RequestHash {get;set;}="";
}
public sealed class ActivityImage
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid? NoticeId {get;set;}
    public Guid? EventId {get;set;}
    public string StorageKey {get;set;}="";
    public long FileSize {get;set;}
    public int DisplayOrder {get;set;}
    public Guid ClientRequestId {get;set;}
    public string RequestHash {get;set;}="";
    public DateTimeOffset CreatedAt {get;set;}
}
public sealed class ResidentActivityReport
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid ReporterUserId {get;set;}
    public Guid? EventId {get;set;}
    public Guid? CarpoolListingId {get;set;}
    public CommunityReportReason Reason {get;set;}
    public string? Description {get;set;}
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset? ReviewedAt {get;set;}
    public string? ResolutionNote {get;set;}
}
