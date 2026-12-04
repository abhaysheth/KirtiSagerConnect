using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public sealed class MarketplaceConfiguration : IEntityTypeConfiguration<MarketplaceListing>,
    IEntityTypeConfiguration<MarketplaceCategory>, IEntityTypeConfiguration<MarketplaceListingImage>
{
    public void Configure(EntityTypeBuilder<MarketplaceListing> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerResidentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Title).HasMaxLength(120).IsRequired();
        b.Property(x => x.Description).HasMaxLength(3000).IsRequired();
        b.Property(x => x.ExpectedExchangeItem).HasMaxLength(1000);
        b.Property(x => x.ContactNumber).HasMaxLength(16).IsRequired();
        b.Property(x => x.WhatsAppNumber).HasMaxLength(16);
        b.Property(x => x.Price).HasPrecision(12,2);
        b.Property(x => x.Version).IsConcurrencyToken();
        b.HasIndex(x => new { x.Status, x.ExpiresAt, x.PublishedAt });
        b.HasIndex(x => new { x.CategoryId, x.ListingType, x.Price });
        b.HasIndex(x => new { x.OwnerResidentId, x.Status });
        b.ToTable("MarketplaceListings", t => {
            t.HasCheckConstraint("CK_Marketplace_Enums", "\"ListingType\" BETWEEN 1 AND 4 AND \"Status\" BETWEEN 1 AND 5 AND \"ContactPreference\" BETWEEN 1 AND 3 AND (\"ItemCondition\" IS NULL OR \"ItemCondition\" BETWEEN 1 AND 4)");
            t.HasCheckConstraint("CK_Marketplace_Price", "\"Price\" IS NULL OR \"Price\" >= 0");
            t.HasCheckConstraint("CK_Marketplace_Type", "(\"ListingType\" <> 1 OR (\"Price\" > 0 AND \"Price\" IS NOT NULL AND \"ItemCondition\" IS NOT NULL)) AND (\"ListingType\" <> 2 OR (\"Price\" = 0 AND \"Price\" IS NOT NULL AND NOT \"IsNegotiable\" AND \"ItemCondition\" IS NOT NULL)) AND (\"ListingType\" <> 4 OR (\"ItemCondition\" IS NOT NULL AND length(trim(\"ExpectedExchangeItem\")) > 0 AND \"ExpectedExchangeItem\" IS NOT NULL))");
        });
    }
    public void Configure(EntityTypeBuilder<MarketplaceCategory> b)
    {
        b.HasKey(x => x.Id); b.Property(x => x.Name).HasMaxLength(80).IsRequired(); b.HasIndex(x => x.Name).IsUnique();
        string[] names = ["Furniture","Electronics","Home Appliances","Baby & Kids","Books & Education","Vehicles & Accessories","Sports & Fitness","Fashion & Accessories","Home & Kitchen","Other"];
        b.HasData(names.Select((name,i) => new MarketplaceCategory { Id = Guid.Parse($"30000000-0000-0000-0000-{i+1:000000000000}"), Name=name, DisplayOrder=i, IsActive=true }));
    }
    public void Configure(EntityTypeBuilder<MarketplaceListingImage> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne<MarketplaceListing>().WithMany(x => x.Images).HasForeignKey(x => x.MarketplaceListingId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.StorageKey).HasMaxLength(40).IsRequired(); b.HasIndex(x => x.StorageKey).IsUnique();
        b.Property(x => x.ContentType).HasMaxLength(30).IsRequired();
        b.HasIndex(x => new { x.MarketplaceListingId, x.DisplayOrder }).IsUnique();
        b.ToTable("MarketplaceListingImages", t => t.HasCheckConstraint("CK_Marketplace_ImageOrder", "\"DisplayOrder\" BETWEEN 0 AND 4 AND \"FileSize\" > 0"));
    }
}
