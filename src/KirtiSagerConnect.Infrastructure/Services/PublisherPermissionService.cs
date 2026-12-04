using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class PublisherPermissionService(AppDbContext db, TimeProvider clock)
{
    public Task<bool> HasPermission(Guid userId, CancellationToken ct = default) =>
        db.UserRoles.AsNoTracking().AnyAsync(x => x.UserId == userId && x.RoleId == RoleIds.NoticePublisher && x.User.IsActive, ct);

    // The returned transaction must remain open through the official-content write.
    public async Task<IDbContextTransaction?> RequireForWrite(Guid userId, CancellationToken ct = default)
    {
        var transaction = await Lock(userId, ct);
        try
        {
            if (!await HasPermission(userId, ct))
                throw new AppException(403, "PUBLISHER_REQUIRED", "Publisher permission is required.");
            return transaction;
        }
        catch
        {
            if (transaction != null) await transaction.DisposeAsync();
            throw;
        }
    }

    // Called only by the owner-operated console, never exposed through an HTTP endpoint.
    public async Task<bool> Change(Guid userId, bool grant, string actor, string reason, CancellationToken ct = default)
    {
        actor = actor.Trim(); reason = reason.Trim();
        if (actor.Length is < 1 or > 256 || reason.Length is < 1 or > 1000)
            throw new ArgumentException("An actor and a bounded audit reason are required.");
        await using var transaction = await Lock(userId, ct);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId, ct);
        if (user == null || (grant && !user.IsActive))
            throw new InvalidOperationException("Target user is unavailable.");
        var membership = await db.UserRoles.SingleOrDefaultAsync(x => x.UserId == userId && x.RoleId == RoleIds.NoticePublisher, ct);
        var changed = grant ? membership == null : membership != null;
        if (grant && membership == null)
            db.UserRoles.Add(new UserRole { Id = Guid.NewGuid(), UserId = userId, RoleId = RoleIds.NoticePublisher, AssignedAt = clock.GetUtcNow() });
        if (!grant && membership != null) db.UserRoles.Remove(membership);
        db.PermissionChangeAudits.Add(new PermissionChangeAudit
        {
            TargetUserId = userId, RoleId = RoleIds.NoticePublisher, ActorIdentity = actor,
            Action = grant ? "Grant" : "Revoke", Reason = reason, Changed = changed, OccurredAt = clock.GetUtcNow()
        });
        await db.SaveChangesAsync(ct);
        if (transaction != null) await transaction.CommitAsync(ct);
        return changed;
    }

    private async Task<IDbContextTransaction?> Lock(Guid userId, CancellationToken ct)
    {
        if (!db.Database.IsRelational()) return null;
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var key = "publisher:" + userId;
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 5))", ct);
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
}
