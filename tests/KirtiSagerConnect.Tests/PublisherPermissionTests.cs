using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KirtiSagerConnect.Tests;

public sealed class PublisherPermissionTests
{
    [Fact]
    public async Task RegistrationDoesNotGrantPublisherAndRevocationIsImmediate()
    {
        using var factory = new KirtiSagerWebAppFactory();
        factory.SeedRoles();
        using var client = await CommunityTests.Resident(factory, "+12025550301");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync();
        var service = new PublisherPermissionService(db, TimeProvider.System);
        Assert.False(await service.HasPermission(user.Id));
        await Assert.ThrowsAsync<AppException>(() => service.RequireForWrite(user.Id));
        Assert.True(await service.Change(user.Id, true, "test-operator", "Synthetic grant"));
        Assert.True(await service.HasPermission(user.Id));
        Assert.False(await service.Change(user.Id, true, "test-operator", "Retry grant"));
        await using (var tx = await service.RequireForWrite(user.Id))
        {
            if (tx != null) await tx.CommitAsync();
        }
        Assert.True(await service.Change(user.Id, false, "test-operator", "Synthetic revoke"));
        Assert.False(await service.HasPermission(user.Id));
        await Assert.ThrowsAsync<AppException>(() => service.RequireForWrite(user.Id));
        var audits = await db.PermissionChangeAudits.ToListAsync();
        Assert.Equal(3, audits.Count);
        Assert.All(audits, audit => Assert.Equal(user.Id, audit.TargetUserId));
        Assert.Single(audits, audit => !audit.Changed);
    }

    [Fact]
    public async Task InactiveUsersCannotGainOrExercisePublisherPermission()
    {
        using var factory = new KirtiSagerWebAppFactory();
        factory.SeedRoles();
        using var client = await CommunityTests.Resident(factory, "+12025550302");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync();
        var service = new PublisherPermissionService(db, TimeProvider.System);
        await service.Change(user.Id, true, "test-operator", "Synthetic grant");
        user.IsActive = false;
        await db.SaveChangesAsync();
        Assert.False(await service.HasPermission(user.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Change(user.Id, true, "test-operator", "Inactive grant"));
        Assert.True(await service.Change(user.Id, false, "test-operator", "Inactive revoke"));
        await Assert.ThrowsAsync<ArgumentException>(() => service.Change(user.Id, false, "", "Missing actor"));
        Assert.Equal(2, await db.PermissionChangeAudits.CountAsync());
    }
}
