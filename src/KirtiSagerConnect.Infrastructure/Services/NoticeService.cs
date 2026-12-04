using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class NoticeService(AppDbContext db, PublisherPermissionService permission, TimeProvider clock, ActivityLocks locks)
{
    static AppException Invalid(string message)=>new(400,"VALIDATION_ERROR",message);
    static AppException Missing()=>new(404,"NOT_FOUND","Notice is unavailable.");
    IQueryable<SocietyNotice> Active()=>db.SocietyNotices.Where(x=>x.ArchivedAt==null && (x.ExpiresAt==null || x.ExpiresAt>clock.GetUtcNow()));
    public Task<int> Unread(Guid user,CancellationToken ct)=>Active().CountAsync(x=>!db.SocietyNoticeReads.Any(r=>r.NoticeId==x.Id && r.UserId==user),ct);
    public async Task<CommunityPage<NoticeDto>> Browse(Guid user,NoticeQuery q,bool manage,CancellationToken ct)
    {
        bool publisher=await permission.HasPermission(user,ct);
        if(manage&&!publisher)throw new AppException(403,"PUBLISHER_REQUIRED","Publisher permission is required.");
        if(q.Page<1||q.Page>10000||q.PageSize<1||q.PageSize>50||q.Q?.Length>200 ||
            q.Category.HasValue&&!Enum.IsDefined(q.Category.Value)||q.Priority.HasValue&&!Enum.IsDefined(q.Priority.Value))throw Invalid("Invalid notice filters.");
        var rows=manage?db.SocietyNotices.AsQueryable():Active();
        if(!string.IsNullOrWhiteSpace(q.Q)){var text=q.Q.Trim().ToLower();rows=rows.Where(x=>x.Title.ToLower().Contains(text)||x.Description.ToLower().Contains(text));}
        if(q.Category.HasValue)rows=rows.Where(x=>x.Category==q.Category);
        if(q.Priority.HasValue)rows=rows.Where(x=>x.Priority==q.Priority);
        if(q.IsRead.HasValue)rows=rows.Where(x=>db.SocietyNoticeReads.Any(r=>r.NoticeId==x.Id&&r.UserId==user)==q.IsRead.Value);
        var total=await rows.CountAsync(ct);
        var notices=await rows.OrderByDescending(x=>x.IsPinned).ThenByDescending(x=>x.Priority).ThenByDescending(x=>x.PublishedAt).ThenBy(x=>x.Id).Skip((q.Page-1)*q.PageSize).Take(q.PageSize).ToListAsync(ct);
        var ids=notices.Select(x=>x.Id).ToArray();
        var reads=await db.SocietyNoticeReads.Where(x=>x.UserId==user&&ids.Contains(x.NoticeId)).Select(x=>x.NoticeId).ToListAsync(ct);
        return new(notices.Select(x=>View(x,reads.Contains(x.Id),publisher)).ToArray(),total,q.Page,q.PageSize);
    }
    NoticeDto View(SocietyNotice x,bool read,bool publisher)=>new(x.Id,x.Category,x.Priority,x.Title,x.Description,x.IsPinned,
        x.ArchivedAt!=null?"Archived":x.ExpiresAt<=clock.GetUtcNow()?"Expired":"Published",x.PublishedAt,x.ExpiresAt,x.UpdatedAt,read,publisher&&x.ArchivedAt==null,x.ConcurrencyVersion);
    public async Task<NoticeDto> Detail(Guid user,Guid id,CancellationToken ct)
    {
        var publisher=await permission.HasPermission(user,ct);
        var row=await db.SocietyNotices.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
        if(!publisher&&row.PublisherUserId!=user&&(row.ArchivedAt!=null||row.ExpiresAt<=clock.GetUtcNow()))throw Missing();
        return View(row,await db.SocietyNoticeReads.AnyAsync(x=>x.NoticeId==id&&x.UserId==user,ct),publisher);
    }
    public async Task<NoticeDto> Save(Guid user,Guid? id,NoticeInput input,CancellationToken ct)
    {
        if(!Enum.IsDefined(input.Category)||!Enum.IsDefined(input.Priority)||string.IsNullOrWhiteSpace(input.Title)||input.Title.Trim().Length>120||string.IsNullOrWhiteSpace(input.Description)||input.Description.Trim().Length>3000||input.ClientRequestId==Guid.Empty)throw Invalid("Enter a category, priority, title and description.");
        await using var tx=await locks.Begin(user,id.HasValue?"notice:"+id:"notice-create:"+user+":"+input.ClientRequestId,ct);
        if(!await permission.HasPermission(user,ct))throw new AppException(403,"PUBLISHER_REQUIRED","Publisher permission is required.");
        var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(input with{Title=input.Title.Trim(),Description=input.Description.Trim(),ConcurrencyVersion=null}))));
        SocietyNotice row;
        if(id==null)
        {
            var retry=await db.SocietyNotices.SingleOrDefaultAsync(x=>x.PublisherUserId==user&&x.ClientRequestId==input.ClientRequestId,ct);
            if(retry!=null){if(retry.RequestHash!=hash)throw new AppException(409,"REQUEST_CONFLICT","Retry the original content.");return await Detail(user,retry.Id,ct);}
            row=new SocietyNotice{PublisherUserId=user,CreatedAt=clock.GetUtcNow(),PublishedAt=clock.GetUtcNow(),ClientRequestId=input.ClientRequestId,RequestHash=hash};
            db.SocietyNotices.Add(row);
        }
        else
        {
            row=await db.SocietyNotices.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
            Check(row,input.ConcurrencyVersion);
        }
        if(input.ExpiresAt.HasValue&&(input.ExpiresAt<=clock.GetUtcNow()||input.ExpiresAt<=row.PublishedAt))throw Invalid("Expiry must be in the future.");
        var old=id==null?(Guid?)null:row.ConcurrencyVersion;
        row.Category=input.Category;row.Priority=input.Priority;row.Title=input.Title.Trim();row.Description=input.Description.Trim();
        row.IsPinned=input.IsPinned;row.ExpiresAt=input.ExpiresAt?.ToUniversalTime();row.UpdatedAt=clock.GetUtcNow();row.LastEditorUserId=user;row.ConcurrencyVersion=Guid.NewGuid();
        Audit(row,user,id==null?"Create":"Edit",old);
        try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){throw new AppException(409,"STALE_VERSION","Refresh the notice and try again.");}
        if(tx!=null)await tx.CommitAsync(ct);
        return await Detail(user,row.Id,ct);
    }
    static void Check(SocietyNotice row,Guid? version)
    {
        if(row.ArchivedAt!=null||version!=row.ConcurrencyVersion)throw new AppException(409,"STALE_VERSION","Refresh the notice; archived notices cannot be changed.");
    }
    void Audit(SocietyNotice row,Guid user,string action,Guid? old)=>db.NoticeChangeAudits.Add(new(){NoticeId=row.Id,ActorUserId=user,Action=action,OccurredAt=clock.GetUtcNow(),OldVersion=old,NewVersion=row.ConcurrencyVersion});
    public async Task<NoticeDto> Archive(Guid user,Guid id,Guid version,CancellationToken ct)
    {
        await using var tx=await locks.Begin(user,"notice:"+id,ct);
        if(!await permission.HasPermission(user,ct))throw new AppException(403,"PUBLISHER_REQUIRED","Publisher permission is required.");
        var row=await db.SocietyNotices.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();Check(row,version);
        row.ArchivedAt=clock.GetUtcNow();row.UpdatedAt=clock.GetUtcNow();row.LastEditorUserId=user;row.ConcurrencyVersion=Guid.NewGuid();Audit(row,user,"Archive",version);
        try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){throw new AppException(409,"STALE_VERSION","Refresh the notice and try again.");}
        if(tx!=null)await tx.CommitAsync(ct);return await Detail(user,id,ct);
    }
    public async Task<int> MarkRead(Guid user,Guid id,CancellationToken ct)
    {
        // Serialize a reader's retries using the existing transaction-lock utility.
        await using var tx=await locks.Begin(null,"notice:"+id,ct);
        if(!await Active().AnyAsync(x=>x.Id==id,ct))throw Missing();
        if(!await db.SocietyNoticeReads.AnyAsync(x=>x.UserId==user&&x.NoticeId==id,ct)){
            db.SocietyNoticeReads.Add(new(){NoticeId=id,UserId=user,ReadAt=clock.GetUtcNow()});await db.SaveChangesAsync(ct);
        }
        if(tx!=null)await tx.CommitAsync(ct);return await Unread(user,ct);
    }
}
