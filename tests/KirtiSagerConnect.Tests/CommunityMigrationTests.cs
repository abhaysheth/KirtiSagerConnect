using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
namespace KirtiSagerConnect.Tests;
public class CommunityMigrationTests
{
    [Fact]public async Task PostgreSql18UpgradePreservesAllPriorModuleRecords(){
        if(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT")==null)return;
        using var f=new KirtiSagerWebAppFactory();using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var migrator=db.GetService<IMigrator>();await migrator.MigrateAsync("20261128195946_ResidentMarketplace");
        var now=DateTimeOffset.UtcNow;var userId=Guid.NewGuid();var vendorId=Guid.NewGuid();var listingId=Guid.NewGuid();
        db.Users.Add(new User{Id=userId,MobileNumber="+12025550301",IsActive=true,IsMobileVerified=true,CreatedAt=now,UpdatedAt=now});
        db.ResidentProfiles.Add(new ResidentProfile{Id=Guid.NewGuid(),UserId=userId,FullName="Upgrade Resident",BlockNumber="T",FlatNumber="1",CreatedAt=now,UpdatedAt=now});
        db.AuthenticationSessions.Add(new AuthenticationSession{Id=Guid.NewGuid(),UserId=userId,RefreshTokenHash=new string('a',64),CreatedAt=now,LastUsedAt=now,ExpiresAt=now.AddDays(30)});
        db.Businesses.Add(new BusinessListing{Id=Guid.NewGuid(),OwnerId=userId,Name="Existing profession",Category="other",Mobile="+12025550301",CreatedAt=now,UpdatedAt=now});
        db.Vendors.Add(new Vendor{Id=vendorId,Name="Existing vendor",NormalizedName="existing vendor",Category="other",Mobile="+12025550301"});
        db.VendorRecommendations.Add(new VendorRecommendation{Id=Guid.NewGuid(),VendorId=vendorId,ResidentId=userId,Note="Synthetic recommendation"});
        db.MarketplaceListings.Add(new MarketplaceListing{Id=listingId,OwnerResidentId=userId,CategoryId=Guid.Parse("30000000-0000-0000-0000-000000000001"),ListingType=MarketplaceType.GiveAway,Title="Existing item",Description="Synthetic existing item",Price=0,ItemCondition=ItemCondition.Good,ContactNumber="+12025550301",ContactPreference=ContactPreference.Call,Status=MarketplaceStatus.Active,CreatedAt=now,UpdatedAt=now,PublishedAt=now,ExpiresAt=now.AddDays(30)});
        db.MarketplaceListingImages.Add(new MarketplaceListingImage{Id=Guid.NewGuid(),MarketplaceListingId=listingId,StorageKey=Guid.NewGuid().ToString("N")+".jpg",FileSize=20,DisplayOrder=0,CreatedAt=now});
        await db.SaveChangesAsync();await migrator.MigrateAsync();
        Assert.Equal(1,await db.Users.CountAsync());Assert.Equal(1,await db.ResidentProfiles.CountAsync());Assert.Equal(1,await db.AuthenticationSessions.CountAsync());
        Assert.Equal(1,await db.Businesses.CountAsync());Assert.Equal(1,await db.Vendors.CountAsync());Assert.Equal(1,await db.VendorRecommendations.CountAsync());
        Assert.Equal(1,await db.MarketplaceListings.CountAsync());Assert.Equal(1,await db.MarketplaceListingImages.CountAsync());
        Assert.Empty(await db.CommunityPosts.ToListAsync());
        await db.Database.OpenConnectionAsync();Assert.Equal(18,((Npgsql.NpgsqlConnection)db.Database.GetDbConnection()).PostgreSqlVersion.Major);
    }
}
