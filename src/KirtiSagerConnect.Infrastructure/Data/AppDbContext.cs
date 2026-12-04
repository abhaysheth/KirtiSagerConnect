using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirtiSagerConnect.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<SocietyEvent> SocietyEvents => Set<SocietyEvent>();
    public DbSet<SocietyEventParticipation> SocietyEventParticipations => Set<SocietyEventParticipation>();
    public DbSet<EventChangeAudit> EventChangeAudits => Set<EventChangeAudit>();
    public DbSet<CarpoolListing> CarpoolListings => Set<CarpoolListing>();
    public DbSet<ActivityImage> ActivityImages => Set<ActivityImage>();
    public DbSet<ResidentActivityReport> ResidentActivityReports => Set<ResidentActivityReport>();
    public DbSet<PermissionChangeAudit> PermissionChangeAudits => Set<PermissionChangeAudit>();
    public DbSet<SocietyNotice> SocietyNotices => Set<SocietyNotice>();
    public DbSet<SocietyNoticeRead> SocietyNoticeReads => Set<SocietyNoticeRead>();
    public DbSet<NoticeChangeAudit> NoticeChangeAudits => Set<NoticeChangeAudit>();
    public DbSet<CommunityPost> CommunityPosts => Set<CommunityPost>();
    public DbSet<CommunityComment> CommunityComments => Set<CommunityComment>();
    public DbSet<CommunityPostImage> CommunityPostImages => Set<CommunityPostImage>();
    public DbSet<CommunityPostReaction> CommunityPostReactions => Set<CommunityPostReaction>();
    public DbSet<CommunityContentReport> CommunityContentReports => Set<CommunityContentReport>();
    public DbSet<MarketplaceListing> MarketplaceListings => Set<MarketplaceListing>();
    public DbSet<MarketplaceCategory> MarketplaceCategories => Set<MarketplaceCategory>();
    public DbSet<MarketplaceListingImage> MarketplaceListingImages => Set<MarketplaceListingImage>();
    public DbSet<ResidentProfile> ResidentProfiles => Set<ResidentProfile>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<AuthenticationSession> AuthenticationSessions => Set<AuthenticationSession>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<BusinessListing> Businesses => Set<BusinessListing>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<VendorRecommendation> VendorRecommendations => Set<VendorRecommendation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        var business = modelBuilder.Entity<BusinessListing>();
        business.HasOne<User>().WithMany().HasForeignKey(b => b.OwnerId);
        business.HasIndex(b => new { b.Active, b.Category });
        business.Property(b => b.ListingType).HasDefaultValue("Business");
        modelBuilder.Entity<Vendor>().HasIndex(v => new { v.Mobile, v.NormalizedName, v.Category }).IsUnique();
        var recommendation = modelBuilder.Entity<VendorRecommendation>();
        recommendation.HasOne<User>().WithMany().HasForeignKey(r => r.ResidentId);
        recommendation.HasIndex(r => new { r.VendorId, r.ResidentId }).IsUnique();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
