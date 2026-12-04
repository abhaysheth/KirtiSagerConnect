using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
namespace KirtiSagerConnect.Tests;
public class MarketplaceMigrationTests
{
    [Fact]
    public async Task PostgreSql18UpgradePreservesExistingRowsAndEnforcesPriceConstraint()
    {
        if(Environment.GetEnvironmentVariable("KSC_TEST_PG_PORT")==null)return;
        using var factory=new KirtiSagerWebAppFactory();
        using var scope=factory.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var migrator=db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261128130355_ProfessionTypes");
        var resident=new User {Id=Guid.NewGuid(),MobileNumber="+12025550199",IsActive=true,IsMobileVerified=true,CreatedAt=DateTimeOffset.UtcNow,UpdatedAt=DateTimeOffset.UtcNow};
        db.Users.Add(resident);
        db.Businesses.Add(new BusinessListing {Id=Guid.NewGuid(),OwnerId=resident.Id,Name="Existing profession",Category="other",Mobile=resident.MobileNumber,CreatedAt=DateTimeOffset.UtcNow,UpdatedAt=DateTimeOffset.UtcNow});
        db.Vendors.Add(new Vendor {Id=Guid.NewGuid(),Name="Existing vendor",NormalizedName="existing vendor",Category="other",Mobile=resident.MobileNumber});
        await db.SaveChangesAsync();
        await migrator.MigrateAsync();
        Assert.Equal(1,await db.Users.CountAsync());Assert.Equal(1,await db.Businesses.CountAsync());Assert.Equal(1,await db.Vendors.CountAsync());Assert.Equal(10,await db.MarketplaceCategories.CountAsync());
        await db.Database.OpenConnectionAsync();
        Assert.Equal(18,((Npgsql.NpgsqlConnection)db.Database.GetDbConnection()).PostgreSqlVersion.Major);
        db.MarketplaceListings.Add(new MarketplaceListing {Id=Guid.NewGuid(),OwnerResidentId=resident.Id,CategoryId=Guid.Parse("30000000-0000-0000-0000-000000000001"),ListingType=MarketplaceType.ForSale,Status=MarketplaceStatus.Active,ContactPreference=ContactPreference.Call,Title="Invalid price",Description="Synthetic constraint test",ContactNumber=resident.MobileNumber,Price=-10,ItemCondition=ItemCondition.Good});
        await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
    }
}
