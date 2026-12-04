using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public sealed class NoticeConfiguration : IEntityTypeConfiguration<SocietyNotice>
{
    public void Configure(EntityTypeBuilder<SocietyNotice> b)
    {
        b.ToTable("SocietyNotices", t => {
            t.HasCheckConstraint("CK_Notice_Enums", "\"Category\" BETWEEN 1 AND 8 AND \"Priority\" BETWEEN 1 AND 3");
            t.HasCheckConstraint("CK_Notice_Expiry", "\"ExpiresAt\" IS NULL OR \"ExpiresAt\" > \"PublishedAt\"");
            t.HasCheckConstraint("CK_Notice_Text", "length(btrim(\"Title\")) > 0 AND length(btrim(\"Description\")) > 0");
        });
        b.HasKey(x=>x.Id);
        b.Property(x=>x.Title).HasMaxLength(120).IsRequired();
        b.Property(x=>x.Description).HasMaxLength(3000).IsRequired();
        b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();
        b.Property(x=>x.ConcurrencyVersion).IsConcurrencyToken();
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.PublisherUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.LastEditorUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.PublisherUserId,x.ClientRequestId}).IsUnique();
        b.HasIndex(x=>new{x.ArchivedAt,x.ExpiresAt,x.Priority,x.PublishedAt});
    }
}
public sealed class NoticeReadConfiguration : IEntityTypeConfiguration<SocietyNoticeRead>
{
    public void Configure(EntityTypeBuilder<SocietyNoticeRead> b)
    {
        b.HasKey(x=>x.Id);
        b.HasOne<SocietyNotice>().WithMany().HasForeignKey(x=>x.NoticeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.NoticeId,x.UserId}).IsUnique();
    }
}
public sealed class NoticeAuditConfiguration : IEntityTypeConfiguration<NoticeChangeAudit>
{
    public void Configure(EntityTypeBuilder<NoticeChangeAudit> b)
    {
        b.HasKey(x=>x.Id);
        b.Property(x=>x.Action).HasMaxLength(20).IsRequired();
        b.HasOne<SocietyNotice>().WithMany().HasForeignKey(x=>x.NoticeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new{x.NoticeId,x.OccurredAt});
    }
}
