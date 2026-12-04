using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace KirtiSagerConnect.Infrastructure.Services;
public sealed class PrivateImageCleanup(AppDbContext db,IFileStorageService storage,TimeProvider clock)
{
    public async Task<int> Run(CancellationToken ct){
        int count=0;var cutoff=clock.GetUtcNow().UtcDateTime.AddHours(-24);
        foreach(var file in storage.Files().Where(f=>f.LastWriteUtc<cutoff)){
            if(!await db.MarketplaceListingImages.AnyAsync(i=>i.StorageKey==file.Key,ct)
                &&!await db.CommunityPostImages.AnyAsync(i=>i.StorageKey==file.Key,ct)
                &&!await db.ActivityImages.AnyAsync(i=>i.StorageKey==file.Key,ct)){
                storage.Delete(file.Key);count++;
            }
        }
        return count;
    }
}
