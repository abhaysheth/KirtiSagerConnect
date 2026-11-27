using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public class ResidentProfileConfiguration : IEntityTypeConfiguration<ResidentProfile>
{
    public void Configure(EntityTypeBuilder<ResidentProfile> builder)
    {
        builder.ToTable("ResidentProfiles");

        builder.HasKey(rp => rp.Id);
        builder.Property(rp => rp.UserId).IsRequired();
        builder.Property(rp => rp.FullName).IsRequired().HasMaxLength(200);
        builder.Property(rp => rp.BlockNumber).IsRequired().HasMaxLength(20);
        builder.Property(rp => rp.FlatNumber).IsRequired().HasMaxLength(20);
        builder.Property(rp => rp.CreatedAt).IsRequired();
        builder.Property(rp => rp.UpdatedAt).IsRequired();

        builder.HasIndex(rp => rp.UserId)
            .IsUnique()
            .HasDatabaseName("IX_ResidentProfiles_UserId");
    }
}
