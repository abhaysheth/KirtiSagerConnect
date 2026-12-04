using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class MarketplaceImageService(AppDbContext db,MarketplaceService listings,IFileStorageService storage,TimeProvider clock)
{
    // PostgreSQL advisory lock serializes count/order mutations across all API instances.
    async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> Lock(Guid id,CancellationToken ct) {
        if(!db.Database.IsNpgsql()) return null;
        var tx=await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString()}, 1))",ct);
        return tx;
    }
    public async Task<MarketplaceDto> Upload(Guid resident,Guid id,Guid version,Stream input,CancellationToken ct) {
        await using var tx=await Lock(id,ct);
        var x=await listings.Get(resident,id,true,ct); listings.CheckVersion(x,version); listings.Editable(x);
        if(x.Images.Count>=5) throw MarketplaceService.Invalid("A listing can contain up to five images.");
        var file=await storage.SaveImage(input,ct);
        try {
            var image=new MarketplaceListingImage {Id=Guid.NewGuid(),MarketplaceListingId=id,StorageKey=file.Key,FileSize=file.Size,DisplayOrder=Enumerable.Range(0,5).First(n=>x.Images.All(i=>i.DisplayOrder!=n)),CreatedAt=clock.GetUtcNow()};
            db.Add(image);
            await listings.Save(x,ct); if(tx!=null) await tx.CommitAsync(ct);
        } catch { storage.Delete(file.Key); throw; }
        return listings.View(x,resident);
    }
    public async Task<MarketplaceDto> Remove(Guid resident,Guid id,Guid imageId,Guid version,CancellationToken ct) {
        await using var tx=await Lock(id,ct);
        var x=await listings.Get(resident,id,true,ct); listings.CheckVersion(x,version); listings.Editable(x);
        var image=x.Images.SingleOrDefault(i=>i.Id==imageId) ?? throw MarketplaceService.Missing();
        db.Remove(image); x.Images.Remove(image); await listings.Save(x,ct); if(tx!=null) await tx.CommitAsync(ct);
        // Unreferenced files are removed by the reconciler, including retries after a process crash.
        return listings.View(x,resident);
    }
    public async Task<MarketplaceDto> Reorder(Guid resident,Guid id,MarketplaceImageOrder input,CancellationToken ct) {
        await using var tx=await Lock(id,ct);
        var x=await listings.Get(resident,id,true,ct); listings.CheckVersion(x,input.Version); listings.Editable(x);
        if(input.ImageIds==null || input.ImageIds.Length!=x.Images.Count || !input.ImageIds.ToHashSet().SetEquals(x.Images.Select(i=>i.Id))) throw MarketplaceService.Invalid("Supply every image exactly once.");
        // Recreate references within one transaction to avoid transient unique-order collisions.
        var images=x.Images.ToArray(); db.RemoveRange(images);
        await db.SaveChangesAsync(ct);
        foreach(var image in images) { image.DisplayOrder=Array.IndexOf(input.ImageIds,image.Id); db.Add(image); }
        await listings.Save(x,ct); if(tx!=null) await tx.CommitAsync(ct);
        return listings.View(x,resident);
    }
    public async Task<Stream> Read(Guid resident,Guid id,Guid imageId,CancellationToken ct) {
        var x=await listings.Get(resident,id,false,ct);
        var image=x.Images.SingleOrDefault(i=>i.Id==imageId) ?? throw MarketplaceService.Missing();
        try {return storage.Open(image.StorageKey);} catch(FileNotFoundException) {throw MarketplaceService.Missing();}
    }
    public async Task<int> Cleanup(CancellationToken ct) {
        int count=0; var cutoff=clock.GetUtcNow().UtcDateTime.AddHours(-24);
        foreach(var file in storage.Files().Where(f=>f.LastWriteUtc<cutoff)) {
            if(!await db.MarketplaceListingImages.AnyAsync(i=>i.StorageKey==file.Key,ct)) {storage.Delete(file.Key);count++;}
        }
        return count;
    }
}
