using KirtiSagerConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace KirtiSagerConnect.Infrastructure.Data.Configurations;

public sealed class CommunityConfiguration : IEntityTypeConfiguration<CommunityPost>,IEntityTypeConfiguration<CommunityComment>,
    IEntityTypeConfiguration<CommunityPostImage>,IEntityTypeConfiguration<CommunityPostReaction>,IEntityTypeConfiguration<CommunityContentReport>
{
    public void Configure(EntityTypeBuilder<CommunityPost> b) {
        b.HasKey(x=>x.Id);
        b.HasOne(x=>x.Author).WithMany().HasForeignKey(x=>x.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x=>x.Title).HasMaxLength(120).IsRequired();b.Property(x=>x.Description).HasMaxLength(3000).IsRequired();
        b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();b.Property(x=>x.ConcurrencyVersion).IsConcurrencyToken();
        b.HasIndex(x=>new{x.AuthorUserId,x.ClientRequestId}).IsUnique();
        b.HasIndex(x=>new{x.Status,x.CreatedAt,x.Id});b.HasIndex(x=>new{x.PostType,x.Status,x.CreatedAt,x.Id});
        b.HasIndex(x=>new{x.AuthorUserId,x.Status,x.CreatedAt,x.Id});
        b.ToTable("CommunityPosts",t=>{
            t.HasCheckConstraint("CK_CommunityPost_Values","\"PostType\" BETWEEN 1 AND 6 AND \"Status\" BETWEEN 1 AND 3 AND \"ContactPreference\" BETWEEN 0 AND 3 AND length(trim(\"Title\")) > 0 AND length(trim(\"Description\")) > 0");
            t.HasCheckConstraint("CK_CommunityPost_Lifecycle","(\"Status\" = 1 AND \"ResolvedAt\" IS NULL AND \"ArchivedAt\" IS NULL) OR (\"Status\" = 2 AND \"PostType\" BETWEEN 2 AND 5 AND \"ResolvedAt\" IS NOT NULL AND \"ArchivedAt\" IS NULL) OR (\"Status\" = 3 AND \"ArchivedAt\" IS NOT NULL)");
        });
    }
    public void Configure(EntityTypeBuilder<CommunityComment> b) {
        b.HasKey(x=>x.Id);b.HasAlternateKey(x=>new{x.Id,x.CommunityPostId});
        b.HasOne<CommunityPost>().WithMany(x=>x.Comments).HasForeignKey(x=>x.CommunityPostId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x=>x.Author).WithMany().HasForeignKey(x=>x.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CommunityComment>().WithMany().HasForeignKey(x=>new{x.ParentCommentId,x.CommunityPostId}).HasPrincipalKey(x=>new{x.Id,x.CommunityPostId}).OnDelete(DeleteBehavior.Restrict);
        b.Property(x=>x.Content).HasMaxLength(1000).IsRequired();b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();
        b.Property(x=>x.ConcurrencyVersion).IsConcurrencyToken();b.HasIndex(x=>new{x.AuthorUserId,x.ClientRequestId}).IsUnique();
        b.HasIndex(x=>new{x.CommunityPostId,x.ParentCommentId,x.CreatedAt,x.Id});
        b.ToTable("CommunityComments",t=>t.HasCheckConstraint("CK_CommunityComment_Content","length(trim(\"Content\")) > 0 AND (\"ParentCommentId\" IS NULL OR \"ParentCommentId\" <> \"Id\")"));
    }
    public void Configure(EntityTypeBuilder<CommunityPostImage> b) {
        b.HasKey(x=>x.Id);b.HasOne<CommunityPost>().WithMany(x=>x.Images).HasForeignKey(x=>x.CommunityPostId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x=>x.StorageKey).HasMaxLength(40).IsRequired();b.HasIndex(x=>x.StorageKey).IsUnique();
        b.Property(x=>x.ContentType).HasMaxLength(30).IsRequired();b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();
        b.HasIndex(x=>new{x.CommunityPostId,x.DisplayOrder}).IsUnique();b.HasIndex(x=>new{x.CommunityPostId,x.ClientRequestId}).IsUnique();
        b.ToTable("CommunityPostImages",t=>t.HasCheckConstraint("CK_CommunityImage_Values","\"DisplayOrder\" BETWEEN 0 AND 2 AND \"FileSize\" > 0 AND \"ContentType\" = 'image/jpeg'"));
    }
    public void Configure(EntityTypeBuilder<CommunityPostReaction> b) {
        b.HasKey(x=>x.Id);b.HasOne<CommunityPost>().WithMany(x=>x.Reactions).HasForeignKey(x=>x.CommunityPostId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);b.HasIndex(x=>new{x.CommunityPostId,x.UserId}).IsUnique();
    }
    public void Configure(EntityTypeBuilder<CommunityContentReport> b) {
        b.HasKey(x=>x.Id);b.HasOne<User>().WithMany().HasForeignKey(x=>x.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CommunityPost>().WithMany().HasForeignKey(x=>x.CommunityPostId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CommunityComment>().WithMany().HasForeignKey(x=>x.CommunityCommentId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x=>x.Description).HasMaxLength(1000);b.Property(x=>x.ResolutionNote).HasMaxLength(1000);
        b.HasIndex(x=>new{x.ReporterUserId,x.CommunityPostId}).IsUnique().HasFilter("\"CommunityPostId\" IS NOT NULL");
        b.HasIndex(x=>new{x.ReporterUserId,x.CommunityCommentId}).IsUnique().HasFilter("\"CommunityCommentId\" IS NOT NULL");
        b.HasIndex(x=>new{x.ReviewedAt,x.CreatedAt});
        b.ToTable("CommunityContentReports",t=>t.HasCheckConstraint("CK_CommunityReport_Target","(\"CommunityPostId\" IS NULL) <> (\"CommunityCommentId\" IS NULL) AND \"Reason\" BETWEEN 1 AND 8"));
    }
}
