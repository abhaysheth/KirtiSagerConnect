using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallenge>
{
    public void Configure(EntityTypeBuilder<OtpChallenge> builder)
    {
        builder.ToTable("OtpChallenges");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.MobileNumber).IsRequired().HasMaxLength(20);
        builder.Property(o => o.OtpHash).IsRequired().HasMaxLength(255);
        builder.Property(o => o.Purpose)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(o => o.ExpiresAt).IsRequired();
        builder.Property(o => o.Attempts).IsRequired().HasDefaultValue(0);
        builder.Property(o => o.IsConsumed).IsRequired().HasDefaultValue(false);
        builder.Property(o => o.CreatedAt).IsRequired();

        builder.HasIndex(o => new { o.MobileNumber, o.Purpose })
            .HasDatabaseName("IX_OtpChallenges_MobileNumber_Purpose");

        builder.HasIndex(o => o.ExpiresAt)
            .HasDatabaseName("IX_OtpChallenges_ExpiresAt");
    }
}
