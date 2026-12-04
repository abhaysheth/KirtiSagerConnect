using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
namespace KirtiSagerConnect.Infrastructure.Services;
// Ordering is publisher first, then target. All Release 5 content writers share these locks.
public sealed class ActivityLocks(AppDbContext db)
{
    public async Task<IDbContextTransaction?> Begin(Guid? actor,string key,CancellationToken ct)
    {
        if(!db.Database.IsNpgsql())return null;
        var tx=await db.Database.BeginTransactionAsync(ct);
        try{
            if(actor.HasValue){var permissionKey="publisher:"+actor;await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({permissionKey}, 5))",ct);}
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 5))",ct);
            return tx;
        }catch{await tx.DisposeAsync();throw;}
    }
}
