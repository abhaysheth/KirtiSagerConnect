using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public static class RoleIds
{
    public static readonly Guid NoticePublisher = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid Resident = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SocietyAdmin = Guid.Parse("22222222-2222-2222-2222-222222222222");
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).IsRequired().HasMaxLength(50);
        builder.Property(r => r.Description).HasMaxLength(200);

        builder.HasIndex(r => r.Name)
            .IsUnique()
            .HasDatabaseName("IX_Roles_Name");

        builder.HasData(
            new Role
            {
                Id = RoleIds.NoticePublisher,
                Name = "NoticePublisher",
                Description = "Publish and manage official society notices and events"
            },
            new Role
            {
                Id = RoleIds.Resident,
                Name = "Resident",
                Description = "Standard resident user"
            },
            new Role
            {
                Id = RoleIds.SocietyAdmin,
                Name = "SocietyAdmin",
                Description = "Society administration privileges"
            }
        );
    }
}

public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");

        builder.HasKey(ur => ur.Id);
        builder.Property(ur => ur.UserId).IsRequired();
        builder.Property(ur => ur.RoleId).IsRequired();
        builder.Property(ur => ur.AssignedAt).IsRequired();

        builder.HasIndex(ur => new { ur.UserId, ur.RoleId })
            .IsUnique()
            .HasDatabaseName("IX_UserRoles_UserId_RoleId");

        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
