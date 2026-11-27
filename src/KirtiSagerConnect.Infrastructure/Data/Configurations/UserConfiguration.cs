using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.MobileNumber).IsRequired().HasMaxLength(20);
        builder.Property(u => u.IsMobileVerified).IsRequired().HasDefaultValue(false);
        builder.Property(u => u.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(u => u.CreatedAt).IsRequired();
        builder.Property(u => u.UpdatedAt).IsRequired();

        builder.HasIndex(u => u.MobileNumber)
            .IsUnique()
            .HasDatabaseName("IX_Users_MobileNumber");

        builder.HasOne(u => u.ResidentProfile)
            .WithOne(rp => rp.User)
            .HasForeignKey<ResidentProfile>(rp => rp.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
