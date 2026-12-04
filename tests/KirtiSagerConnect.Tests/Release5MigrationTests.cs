using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
namespace KirtiSagerConnect.Tests;
public sealed class Release5MigrationTests
{
    [Fact]public async Task PostgreSql18UpgradePreservesCommunityAndExistingData(){
        if(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT")==null)return;
        using var f=new KirtiSagerWebAppFactory();using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var migrator=db.GetService<IMigrator>();await migrator.MigrateAsync("20261204050027_ResidentCommunity");
        var now=DateTimeOffset.UtcNow;var user=Guid.NewGuid();var post=Guid.NewGuid();var comment=Guid.NewGuid();var vendor=Guid.NewGuid();var listing=Guid.NewGuid();
        db.Users.Add(new(){Id=user,MobileNumber="+12025550601",IsActive=true,IsMobileVerified=true,CreatedAt=now,UpdatedAt=now});
        db.ResidentProfiles.Add(new(){Id=Guid.NewGuid(),UserId=user,FullName="Synthetic upgrade resident",BlockNumber="T",FlatNumber="1",CreatedAt=now,UpdatedAt=now});
        db.AuthenticationSessions.Add(new(){Id=Guid.NewGuid(),UserId=user,RefreshTokenHash=new string('a',64),CreatedAt=now,LastUsedAt=now,ExpiresAt=now.AddDays(30)});
        db.Businesses.Add(new(){Id=Guid.NewGuid(),OwnerId=user,Name="Synthetic profession",Category="other",Mobile="+12025550601",CreatedAt=now,UpdatedAt=now});
        db.Vendors.Add(new(){Id=vendor,Name="Synthetic vendor",NormalizedName="synthetic vendor",Category="other",Mobile="+12025550601"});
        db.VendorRecommendations.Add(new(){Id=Guid.NewGuid(),VendorId=vendor,ResidentId=user,Note="Synthetic"});
        db.MarketplaceListings.Add(new(){Id=listing,OwnerResidentId=user,CategoryId=Guid.Parse("30000000-0000-0000-0000-000000000001"),ListingType=MarketplaceType.GiveAway,Title="Synthetic item",Description="Upgrade fixture",Price=0,ItemCondition=ItemCondition.Good,ContactNumber="+12025550601",ContactPreference=ContactPreference.Call,Status=MarketplaceStatus.Active,CreatedAt=now,UpdatedAt=now,PublishedAt=now,ExpiresAt=now.AddDays(30)});
        db.MarketplaceListingImages.Add(new(){Id=Guid.NewGuid(),MarketplaceListingId=listing,StorageKey=Guid.NewGuid().ToString("N")+".jpg",FileSize=20,DisplayOrder=0,CreatedAt=now});
        db.CommunityPosts.Add(new(){Id=post,AuthorUserId=user,PostType=CommunityPostType.AskCommunity,Title="Upgrade question",Description="Synthetic question",CreatedAt=now,UpdatedAt=now,ClientRequestId=Guid.NewGuid(),RequestHash=new string('a',64)});
        db.CommunityComments.Add(new(){Id=comment,CommunityPostId=post,AuthorUserId=user,Content="Synthetic reply",CreatedAt=now,UpdatedAt=now,ClientRequestId=Guid.NewGuid(),RequestHash=new string('b',64)});
        db.CommunityPostReactions.Add(new(){Id=Guid.NewGuid(),CommunityPostId=post,UserId=user,CreatedAt=now});
        db.CommunityPostImages.Add(new(){Id=Guid.NewGuid(),CommunityPostId=post,StorageKey=Guid.NewGuid().ToString("N")+".jpg",FileSize=20,DisplayOrder=0,CreatedAt=now,ClientRequestId=Guid.NewGuid(),RequestHash=new string('c',64)});
        db.CommunityContentReports.Add(new(){Id=Guid.NewGuid(),ReporterUserId=user,CommunityCommentId=comment,Reason=CommunityReportReason.Other,Description="Synthetic report",CreatedAt=now});
        await db.SaveChangesAsync();await migrator.MigrateAsync();
        Assert.Equal(1,await db.Users.CountAsync());Assert.Equal(1,await db.ResidentProfiles.CountAsync());Assert.Equal(1,await db.AuthenticationSessions.CountAsync());
        Assert.Equal(1,await db.Businesses.CountAsync());Assert.Equal(1,await db.Vendors.CountAsync());Assert.Equal(1,await db.VendorRecommendations.CountAsync());
        Assert.Equal(1,await db.MarketplaceListings.CountAsync());Assert.Equal(1,await db.MarketplaceListingImages.CountAsync());
        Assert.Equal(1,await db.CommunityPosts.CountAsync());Assert.Equal(1,await db.CommunityComments.CountAsync());Assert.Equal(1,await db.CommunityPostReactions.CountAsync());Assert.Equal(1,await db.CommunityPostImages.CountAsync());Assert.Equal(1,await db.CommunityContentReports.CountAsync());
        Assert.Empty(await db.SocietyNotices.ToListAsync());Assert.Empty(await db.SocietyEvents.ToListAsync());Assert.Empty(await db.CarpoolListings.ToListAsync());
        Assert.False(await db.UserRoles.AnyAsync(r=>r.Role.Name=="NoticePublisher"));
        await db.Database.OpenConnectionAsync();Assert.Equal(18,((Npgsql.NpgsqlConnection)db.Database.GetDbConnection()).PostgreSqlVersion.Major);
    }
}
