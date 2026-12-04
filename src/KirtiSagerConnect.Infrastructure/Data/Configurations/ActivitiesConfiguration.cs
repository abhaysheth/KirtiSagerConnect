using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace KirtiSagerConnect.Infrastructure.Data.Configurations;
public sealed class EventConfiguration : IEntityTypeConfiguration<SocietyEvent>
{
    public void Configure(EntityTypeBuilder<SocietyEvent> b){
        b.ToTable("SocietyEvents",t=>{
            t.HasCheckConstraint("CK_Event_Enums","\"Category\" BETWEEN 1 AND 8 AND \"Status\" BETWEEN 1 AND 3 AND \"ContactPreference\" BETWEEN 0 AND 3");
            t.HasCheckConstraint("CK_Event_Dates","(\"EndsAt\" IS NULL OR \"EndsAt\" > \"StartsAt\") AND (\"RsvpDeadline\" IS NULL OR \"RsvpDeadline\" <= \"StartsAt\")");
            t.HasCheckConstraint("CK_Event_Capacity","\"MaximumParticipants\" IS NULL OR \"MaximumParticipants\" BETWEEN 1 AND 10000");
            t.HasCheckConstraint("CK_Event_Text","length(btrim(\"Title\")) > 0 AND length(btrim(\"Description\")) > 0 AND length(btrim(\"Venue\")) > 0");
        });
        b.HasKey(x=>x.Id);b.Property(x=>x.Title).HasMaxLength(120).IsRequired();b.Property(x=>x.Description).HasMaxLength(3000).IsRequired();b.Property(x=>x.Venue).HasMaxLength(200).IsRequired();
        b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();b.Property(x=>x.ConcurrencyVersion).IsConcurrencyToken();
        b.HasOne(x=>x.Organizer).WithMany().HasForeignKey(x=>x.OrganizerUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.OrganizerUserId,x.ClientRequestId}).IsUnique();b.HasIndex(x=>new{x.Status,x.StartsAt,x.Category});
    }
}
public sealed class ParticipationConfiguration : IEntityTypeConfiguration<SocietyEventParticipation>
{
    public void Configure(EntityTypeBuilder<SocietyEventParticipation> b){
        b.ToTable("SocietyEventParticipations",t=>t.HasCheckConstraint("CK_Participation_Status","\"Status\" BETWEEN 1 AND 2"));
        b.HasKey(x=>x.Id);b.HasOne(x=>x.Event).WithMany(x=>x.Participations).HasForeignKey(x=>x.EventId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.EventId,x.UserId}).IsUnique();b.HasIndex(x=>new{x.UserId,x.Status});
    }
}
public sealed class EventAuditConfiguration : IEntityTypeConfiguration<EventChangeAudit>
{
    public void Configure(EntityTypeBuilder<EventChangeAudit> b){
        b.HasKey(x=>x.Id);b.Property(x=>x.Action).HasMaxLength(30).IsRequired();
        b.HasOne<SocietyEvent>().WithMany().HasForeignKey(x=>x.EventId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.EventId,x.OccurredAt});
    }
}
public sealed class RideConfiguration : IEntityTypeConfiguration<CarpoolListing>
{
    public void Configure(EntityTypeBuilder<CarpoolListing> b){
        b.ToTable("CarpoolListings",t=>{
            t.HasCheckConstraint("CK_Ride_Enums","\"ListingType\" BETWEEN 1 AND 2 AND \"ScheduleType\" BETWEEN 1 AND 2 AND \"Status\" BETWEEN 1 AND 4 AND \"ContactPreference\" BETWEEN 1 AND 3 AND \"CostSharingPreference\" BETWEEN 1 AND 3");
            t.HasCheckConstraint("CK_Ride_Seats","\"Seats\" BETWEEN 1 AND 8");
            t.HasCheckConstraint("CK_Ride_Schedule","(\"ScheduleType\" = 1 AND \"DepartureDate\" IS NOT NULL AND \"RecurringWeekdays\" = 0) OR (\"ScheduleType\" = 2 AND \"DepartureDate\" IS NULL AND \"RecurringWeekdays\" BETWEEN 1 AND 127)");
            t.HasCheckConstraint("CK_Ride_Return","\"ReturnTime\" IS NULL OR \"ReturnTime\" > \"DepartureTime\"");
            t.HasCheckConstraint("CK_Ride_Text","length(btrim(\"PickupLocation\")) > 0 AND length(btrim(\"Destination\")) > 0");
            t.HasCheckConstraint("CK_Ride_Zone","\"TimeZoneId\" = 'Asia/Kolkata'");
        });
        b.HasKey(x=>x.Id);b.Property(x=>x.PickupLocation).HasMaxLength(200).IsRequired();b.Property(x=>x.Destination).HasMaxLength(200).IsRequired();b.Property(x=>x.Description).HasMaxLength(3000).IsRequired();b.Property(x=>x.TimeZoneId).HasMaxLength(50).IsRequired();
        b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();b.Property(x=>x.ConcurrencyVersion).IsConcurrencyToken();
        b.HasOne(x=>x.Owner).WithMany().HasForeignKey(x=>x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.OwnerUserId,x.ClientRequestId}).IsUnique();b.HasIndex(x=>new{x.Status,x.ExpiresAt,x.ListingType,x.ScheduleType});
    }
}
public sealed class ActivityImageConfiguration : IEntityTypeConfiguration<ActivityImage>
{
    public void Configure(EntityTypeBuilder<ActivityImage> b){
        b.ToTable("ActivityImages",t=>{
            t.HasCheckConstraint("CK_ActivityImage_Target","(\"NoticeId\" IS NOT NULL AND \"EventId\" IS NULL AND \"DisplayOrder\" BETWEEN 0 AND 2) OR (\"NoticeId\" IS NULL AND \"EventId\" IS NOT NULL AND \"DisplayOrder\" = 0)");
            t.HasCheckConstraint("CK_ActivityImage_Size","\"FileSize\" > 0");
        });
        b.HasKey(x=>x.Id);b.Property(x=>x.StorageKey).HasMaxLength(160).IsRequired();b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();
        b.HasOne<SocietyNotice>().WithMany().HasForeignKey(x=>x.NoticeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<SocietyEvent>().WithMany().HasForeignKey(x=>x.EventId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>x.StorageKey).IsUnique();
        b.HasIndex(x=>new{x.NoticeId,x.DisplayOrder}).IsUnique().HasFilter("\"NoticeId\" IS NOT NULL");
        b.HasIndex(x=>x.EventId).IsUnique().HasFilter("\"EventId\" IS NOT NULL");
        b.HasIndex(x=>new{x.NoticeId,x.ClientRequestId}).IsUnique().HasFilter("\"NoticeId\" IS NOT NULL");
    }
}
public sealed class ActivityReportConfiguration : IEntityTypeConfiguration<ResidentActivityReport>
{
    public void Configure(EntityTypeBuilder<ResidentActivityReport> b){
        b.ToTable("ResidentActivityReports",t=>{
            t.HasCheckConstraint("CK_ActivityReport_Target","(\"EventId\" IS NOT NULL AND \"CarpoolListingId\" IS NULL) OR (\"EventId\" IS NULL AND \"CarpoolListingId\" IS NOT NULL)");
            t.HasCheckConstraint("CK_ActivityReport_Reason","\"Reason\" BETWEEN 1 AND 8");
        });
        b.HasKey(x=>x.Id);b.Property(x=>x.Description).HasMaxLength(1000);b.Property(x=>x.ResolutionNote).HasMaxLength(1000);
        b.HasOne<SocietyEvent>().WithMany().HasForeignKey(x=>x.EventId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CarpoolListing>().WithMany().HasForeignKey(x=>x.CarpoolListingId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.ReporterUserId,x.EventId}).IsUnique().HasFilter("\"EventId\" IS NOT NULL");
        b.HasIndex(x=>new{x.ReporterUserId,x.CarpoolListingId}).IsUnique().HasFilter("\"CarpoolListingId\" IS NOT NULL");
        b.HasIndex(x=>new{x.ReviewedAt,x.CreatedAt});
    }
}
