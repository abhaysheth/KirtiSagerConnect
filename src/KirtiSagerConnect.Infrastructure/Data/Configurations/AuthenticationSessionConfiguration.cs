using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public class AuthenticationSessionConfiguration : IEntityTypeConfiguration<AuthenticationSession>
{
    public void Configure(EntityTypeBuilder<AuthenticationSession> builder)
    {
        builder.ToTable("AuthenticationSessions");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.UserId).IsRequired();
        builder.Property(s => s.RefreshTokenHash).IsRequired().HasMaxLength(255);
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.ExpiresAt).IsRequired();
        builder.Property(s => s.LastUsedAt).IsRequired();
        builder.Property(s => s.RevokedAt).IsRequired(false);
        builder.Property(s => s.DeviceInfo).HasMaxLength(500);

        builder.HasIndex(s => s.UserId)
            .HasDatabaseName("IX_AuthSessions_UserId");

        builder.HasIndex(s => s.RefreshTokenHash)
            .IsUnique()
            .HasDatabaseName("IX_AuthSessions_RefreshTokenHash");

        builder.HasOne(s => s.User)
            .WithMany(u => u.AuthenticationSessions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
