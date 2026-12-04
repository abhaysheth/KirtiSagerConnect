using System.Security.Cryptography;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class CommunityImageService(AppDbContext db,CommunityService community,IFileStorageService storage,TimeProvider clock)
{
    public async Task<CommunityPostDto> Upload(Guid user,Guid id,Guid version,Guid requestId,Stream input,CancellationToken ct){
        CommunityService.Key(requestId);
        await using var tx=await community.Lock(ct,"post:"+id);
        var p=await community.Get(user,id,true,ct);
        using var buffer=new MemoryStream();var chunk=new byte[81920];int n;
        while((n=await input.ReadAsync(chunk,ct))>0){if(buffer.Length+n>LocalFileStorageService.MaxBytes)throw CommunityService.Invalid("Images must be 5 MB or smaller.");buffer.Write(chunk,0,n);}
        var hash=Convert.ToHexString(SHA256.HashData(buffer.ToArray()));
        var existing=p.Images.SingleOrDefault(i=>i.ClientRequestId==requestId);
        if(existing!=null){if(existing.RequestHash!=hash)throw CommunityService.Conflict("Image request identifier has already been used.");return await community.View(user,id,ct);}
        CommunityService.Active(p);CommunityService.Version(p.ConcurrencyVersion,version);
        if(p.Images.Count>=3)throw CommunityService.Invalid("A post can have up to three photographs.");
        buffer.Position=0;var stored=await storage.SaveImage(buffer,ct);
        try{
            db.Add(new CommunityPostImage {Id=Guid.NewGuid(),CommunityPostId=id,StorageKey=stored.Key,FileSize=stored.Size,DisplayOrder=Enumerable.Range(0,3).First(x=>p.Images.All(i=>i.DisplayOrder!=x)),ClientRequestId=requestId,RequestHash=hash,CreatedAt=clock.GetUtcNow()});
            p.ConcurrencyVersion=Guid.NewGuid();await community.Save(ct);if(tx!=null)await tx.CommitAsync(ct);
        }catch{storage.Delete(stored.Key);throw;}
        return await community.View(user,id,ct);
    }
    public async Task<CommunityPostDto> Remove(Guid user,Guid id,Guid imageId,Guid version,CancellationToken ct){
        await using var tx=await community.Lock(ct,"post:"+id);var p=await community.Get(user,id,true,ct);
        CommunityService.Active(p);CommunityService.Version(p.ConcurrencyVersion,version);
        var image=p.Images.SingleOrDefault(x=>x.Id==imageId)??throw CommunityService.Missing();
        db.Remove(image);p.ConcurrencyVersion=Guid.NewGuid();await community.Save(ct);if(tx!=null)await tx.CommitAsync(ct);
        return await community.View(user,id,ct);
    }
    public async Task<CommunityPostDto> Reorder(Guid user,Guid id,CommunityImageOrder input,CancellationToken ct){
        await using var tx=await community.Lock(ct,"post:"+id);var p=await community.Get(user,id,true,ct);
        CommunityService.Active(p);CommunityService.Version(p.ConcurrencyVersion,input.ConcurrencyVersion);
        if(input.ImageIds==null||input.ImageIds.Length!=p.Images.Count||!input.ImageIds.ToHashSet().SetEquals(p.Images.Select(i=>i.Id)))throw CommunityService.Invalid("Supply every photo exactly once.");
        var images=p.Images.ToArray();db.RemoveRange(images);await community.Save(ct);
        foreach(var image in images){image.DisplayOrder=Array.IndexOf(input.ImageIds,image.Id);db.Add(image);}
        p.ConcurrencyVersion=Guid.NewGuid();await community.Save(ct);if(tx!=null)await tx.CommitAsync(ct);
        return await community.View(user,id,ct);
    }
    public async Task<Stream> Read(Guid user,Guid id,Guid imageId,CancellationToken ct){
        var p=await community.Get(user,id,false,ct);var image=p.Images.SingleOrDefault(i=>i.Id==imageId)??throw CommunityService.Missing();
        try{return storage.Open(image.StorageKey);}catch(FileNotFoundException){throw CommunityService.Missing();}
    }
}
