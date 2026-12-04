using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public sealed class PermissionChangeAuditConfiguration : IEntityTypeConfiguration<PermissionChangeAudit>
{
    public void Configure(EntityTypeBuilder<PermissionChangeAudit> builder)
    {
        builder.ToTable("PermissionChangeAudits", t => t.HasCheckConstraint("CK_PermissionAudit_Action", "\"Action\" IN ('Grant', 'Revoke')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ActorIdentity).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TargetUserId, x.OccurredAt });
    }
}
