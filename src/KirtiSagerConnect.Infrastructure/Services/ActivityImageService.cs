using System.Security.Cryptography;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using static KirtiSagerConnect.Infrastructure.Services.CommunityService;
namespace KirtiSagerConnect.Infrastructure.Services;
public sealed class ActivityImageService(AppDbContext db,ActivityLocks locks,PublisherPermissionService permissions,NoticeService notices,EventService events,IFileStorageService storage,TimeProvider clock)
{
    IQueryable<ActivityImage> Images(Guid id,bool isEvent)=>db.ActivityImages.Where(i=>isEvent?i.EventId==id:i.NoticeId==id);
    public async Task<IReadOnlyList<CommunityImageDto>> List(Guid user,Guid id,bool isEvent,CancellationToken ct){
        await Visible(user,id,isEvent,ct);
        return await Images(id,isEvent).OrderBy(i=>i.DisplayOrder).Select(i=>new CommunityImageDto(i.Id,i.DisplayOrder,"/api/v1/"+(isEvent?"events":"notices")+"/"+id+"/images/"+i.Id)).ToListAsync(ct);
    }
    async Task Visible(Guid user,Guid id,bool isEvent,CancellationToken ct){if(isEvent)await events.Get(user,id,ct);else await notices.Detail(user,id,ct);}
    async Task<Guid> Editable(Guid user,Guid id,bool isEvent,CancellationToken ct){
        if(isEvent){var e=await events.Get(user,id,ct);await events.Authorize(user,e,ct);events.Editable(e);return e.ConcurrencyVersion;}
        if(!await permissions.HasPermission(user,ct))throw new AppException(403,"PUBLISHER_REQUIRED","Publisher permission is required.");
        var n=await db.SocietyNotices.SingleOrDefaultAsync(n=>n.Id==id,ct)??throw Missing();
        if(n.ArchivedAt!=null)throw Conflict("Archived notices cannot be changed.");return n.ConcurrencyVersion;
    }
    async Task Touch(Guid user,Guid id,bool isEvent,Guid old,string action,CancellationToken ct){
        if(isEvent){var e=await db.SocietyEvents.SingleAsync(e=>e.Id==id,ct);e.ConcurrencyVersion=Guid.NewGuid();events.Audit(e,user,action,old);}
        else{var n=await db.SocietyNotices.SingleAsync(n=>n.Id==id,ct);n.ConcurrencyVersion=Guid.NewGuid();n.LastEditorUserId=user;db.NoticeChangeAudits.Add(new(){NoticeId=id,ActorUserId=user,Action=action,OccurredAt=clock.GetUtcNow(),OldVersion=old,NewVersion=n.ConcurrencyVersion});}
        await events.SaveChanges(ct);
    }
    public async Task<object> View(Guid user,Guid id,bool isEvent,CancellationToken ct)=>isEvent?await events.Detail(user,id,ct):await notices.Detail(user,id,ct);
    public async Task<object> Upload(Guid user,Guid id,bool isEvent,Guid version,Guid requestId,Stream input,CancellationToken ct){
        Key(requestId);await using var tx=await locks.Begin(user,(isEvent?"event:":"notice:")+id,ct);
        var current=await Editable(user,id,isEvent,ct);
        using var buffer=new MemoryStream();var bytes=new byte[81920];int size;
        while((size=await input.ReadAsync(bytes,ct))>0){if(buffer.Length+size>LocalFileStorageService.MaxBytes)throw Invalid("Images must be 5 MB or smaller.");buffer.Write(bytes,0,size);}
        var hash=Convert.ToHexString(SHA256.HashData(buffer.ToArray()));
        var images=await Images(id,isEvent).ToListAsync(ct);var retry=images.SingleOrDefault(i=>i.ClientRequestId==requestId);
        if(retry!=null){if(retry.RequestHash!=hash)throw Conflict("Retry the original image.");return await View(user,id,isEvent,ct);}
        Version(current,version);
        if(!isEvent&&images.Count>=3)throw Invalid("A notice can have at most three images.");
        buffer.Position=0;var saved=await storage.SaveImage(buffer,ct);
        try{
            if(isEvent&&images.Count>0){db.RemoveRange(images);await events.SaveChanges(ct);}
            db.ActivityImages.Add(new(){NoticeId=isEvent?null:id,EventId=isEvent?id:null,StorageKey=saved.Key,FileSize=saved.Size,DisplayOrder=isEvent?0:Enumerable.Range(0,3).First(n=>images.All(i=>i.DisplayOrder!=n)),ClientRequestId=requestId,RequestHash=hash,CreatedAt=clock.GetUtcNow()});
            await Touch(user,id,isEvent,current,"ImageUpload",ct);if(tx!=null)await tx.CommitAsync(ct);
        }catch{storage.Delete(saved.Key);throw;}
        return await View(user,id,isEvent,ct);
    }
    public async Task<object> Remove(Guid user,Guid id,bool isEvent,Guid imageId,Guid version,CancellationToken ct){
        await using var tx=await locks.Begin(user,(isEvent?"event:":"notice:")+id,ct);
        Version(await Editable(user,id,isEvent,ct),version);
        var image=await Images(id,isEvent).SingleOrDefaultAsync(i=>i.Id==imageId,ct)??throw Missing();db.Remove(image);
        await Touch(user,id,isEvent,version,"ImageRemove",ct);if(tx!=null)await tx.CommitAsync(ct);return await View(user,id,isEvent,ct);
    }
    public async Task<object> Reorder(Guid user,Guid id,CommunityImageOrder input,CancellationToken ct){
        await using var tx=await locks.Begin(user,"notice:"+id,ct);Version(await Editable(user,id,false,ct),input.ConcurrencyVersion);
        var images=await Images(id,false).ToListAsync(ct);
        if(input.ImageIds==null||input.ImageIds.Length!=images.Count||!input.ImageIds.ToHashSet().SetEquals(images.Select(i=>i.Id)))throw Invalid("Supply each image exactly once.");
        db.RemoveRange(images);await events.SaveChanges(ct);
        foreach(var image in images){image.DisplayOrder=Array.IndexOf(input.ImageIds,image.Id);db.Add(image);}
        await Touch(user,id,false,input.ConcurrencyVersion,"ImageOrder",ct);if(tx!=null)await tx.CommitAsync(ct);return await View(user,id,false,ct);
    }
    public async Task<Stream> Read(Guid user,Guid id,bool isEvent,Guid imageId,CancellationToken ct){
        await Visible(user,id,isEvent,ct);var image=await Images(id,isEvent).SingleOrDefaultAsync(i=>i.Id==imageId,ct)??throw Missing();
        try{return storage.Open(image.StorageKey);}catch(FileNotFoundException){throw Missing();}
    }
}
