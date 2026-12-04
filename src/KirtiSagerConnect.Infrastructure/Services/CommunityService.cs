using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class CommunityService(AppDbContext db,TimeProvider clock)
{
    public static AppException Invalid(string message)=>new(400,"INVALID_INPUT",message);
    public static AppException Missing()=>new(404,"NOT_FOUND","Community content could not be found.");
    public static AppException Conflict(string message="This content changed. Refresh before trying again.")=>new(409,"CONFLICT",message);
    public static string Text(string? text,int max) {var value=text?.Trim()??"";if(value.Length<1||value.Length>max)throw Invalid($"Enter between 1 and {max} characters.");return value;}
    public static string Hash(object value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value))));
    public static void Key(Guid key){if(key==Guid.Empty)throw Invalid("A request identifier is required.");}
    public static void Version(Guid current,Guid? expected){if(current!=expected)throw Conflict();}
    public static void Active(CommunityPost p){if(p.Status!=CommunityStatus.Active)throw Conflict("Only active posts accept changes or new comments.");}
    public async Task<IDbContextTransaction?> Lock(CancellationToken ct,params string[] keys) {
        if(!db.Database.IsNpgsql())return null;
        var tx=await db.Database.BeginTransactionAsync(ct);
        try {foreach(var key in keys.Order())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 4))",ct);return tx;}
        catch {await tx.DisposeAsync();throw;}
    }
    public async Task Save(CancellationToken ct){try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){throw Conflict();}}
    public async Task<CommunityPost> Get(Guid user,Guid id,bool own,CancellationToken ct){
        var p=await db.CommunityPosts.Include(x=>x.Author).ThenInclude(x=>x.ResidentProfile).Include(x=>x.Images).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
        if(own?p.AuthorUserId!=user:p.Status==CommunityStatus.Archived&&p.AuthorUserId!=user)throw Missing();return p;
    }
    IQueryable<CommunityPostDto> Project(IQueryable<CommunityPost> query,Guid user,bool detail)=>query.Select(p=>new CommunityPostDto(
        p.Id,p.PostType,p.Title,detail?p.Description:(p.Description.Length>240?p.Description.Substring(0,240):p.Description),
        detail?p.ContactPreference:CommunityContact.None,detail&&p.ContactPreference!=CommunityContact.None?p.Author.MobileNumber:null,
        p.Status,p.Author.ResidentProfile!=null?p.Author.ResidentProfile.FullName:"Resident",p.AuthorUserId==user,p.CreatedAt,p.UpdatedAt,p.ResolvedAt,p.ArchivedAt,p.ConcurrencyVersion,
        p.Reactions.Count,p.Reactions.Any(r=>r.UserId==user),p.Comments.Count(c=>!c.IsArchived),
        p.Images.OrderBy(i=>i.DisplayOrder).Select(i=>new CommunityImageDto(i.Id,i.DisplayOrder,"/api/v1/community/posts/"+p.Id+"/images/"+i.Id)).ToList()));
    public Task<CommunityPostDto> View(Guid user,Guid id,CancellationToken ct)=>Project(db.CommunityPosts.AsNoTracking().Where(p=>p.Id==id),user,true).SingleAsync(ct);
    public async Task<CommunityPage<CommunityPostDto>> Browse(Guid user,CommunityQuery input,bool mine,CancellationToken ct) {
        if(input.Page is <1 or >10000 || input.PageSize is <1 or >50 || input.PostType.HasValue&&!Enum.IsDefined(input.PostType.Value)||input.Status.HasValue&&!Enum.IsDefined(input.Status.Value))throw Invalid("Invalid filter.");
        var q=db.CommunityPosts.AsNoTracking();
        q=mine?q.Where(p=>p.AuthorUserId==user):q.Where(p=>p.Status!=CommunityStatus.Archived);
        if(input.PostType.HasValue)q=q.Where(p=>p.PostType==input.PostType);
        if(input.Status.HasValue)q=q.Where(p=>p.Status==input.Status);
        q=input.Filter switch{
            "all"=>q,"discussion"=>q.Where(p=>p.PostType==CommunityPostType.GeneralDiscussion),
            "questions"=>q.Where(p=>p.PostType==CommunityPostType.AskCommunity),"help"=>q.Where(p=>p.PostType==CommunityPostType.RequestHelp),
            "lost-found"=>q.Where(p=>p.PostType==CommunityPostType.LostItem||p.PostType==CommunityPostType.FoundItem),
            "suggestions"=>q.Where(p=>p.PostType==CommunityPostType.Suggestion),_=>throw Invalid("Invalid post filter.")};
        if(!string.IsNullOrWhiteSpace(input.Q)){var term=input.Q.Trim().ToLowerInvariant();q=q.Where(p=>p.Title.ToLower().Contains(term)||p.Description.ToLower().Contains(term));}
        var count=await q.CountAsync(ct);
        return new(await Project(q.OrderByDescending(p=>p.CreatedAt).ThenBy(p=>p.Id).Skip((input.Page-1)*input.PageSize).Take(input.PageSize),user,false).ToListAsync(ct),count,input.Page,input.PageSize);
    }
    static CommunityPostInput Valid(CommunityPostInput input){
        if(!Enum.IsDefined(input.PostType)||!Enum.IsDefined(input.ContactPreference))throw Invalid("Choose a valid post type and contact preference.");
        return input with{Title=Text(input.Title,120),Description=Text(input.Description,3000)};
    }
    public async Task<CommunityPostDto> Create(Guid user,CommunityPostInput input,CancellationToken ct){
        input=Valid(input);Key(input.ClientRequestId);var hash=Hash(new{input.PostType,input.Title,input.Description,input.ContactPreference});
        await using var tx=await Lock(ct,"create:"+user+":"+input.ClientRequestId);
        var old=await db.CommunityPosts.SingleOrDefaultAsync(p=>p.AuthorUserId==user&&p.ClientRequestId==input.ClientRequestId,ct);
        if(old!=null){if(old.RequestHash!=hash)throw Conflict("This request was already used for different content.");return await View(user,old.Id,ct);}
        var p=new CommunityPost {Id=Guid.NewGuid(),AuthorUserId=user,PostType=input.PostType,Title=input.Title,Description=input.Description,ContactPreference=input.ContactPreference,ClientRequestId=input.ClientRequestId,RequestHash=hash,CreatedAt=clock.GetUtcNow(),UpdatedAt=clock.GetUtcNow()};
        p.UpdatedAt=p.CreatedAt;db.Add(p);await Save(ct);if(tx!=null)await tx.CommitAsync(ct);return await View(user,p.Id,ct);
    }
    public async Task<CommunityPostDto> Update(Guid user,Guid id,CommunityPostInput input,CancellationToken ct){
        input=Valid(input);await using var tx=await Lock(ct,"post:"+id);
        var p=await Get(user,id,true,ct);Version(p.ConcurrencyVersion,input.ConcurrencyVersion);Active(p);
        p.Title=input.Title;p.Description=input.Description;p.PostType=input.PostType;p.ContactPreference=input.ContactPreference;p.UpdatedAt=clock.GetUtcNow();p.ConcurrencyVersion=Guid.NewGuid();
        await Save(ct);if(tx!=null)await tx.CommitAsync(ct);return await View(user,id,ct);
    }
    public async Task<CommunityPostDto> Status(Guid user,Guid id,CommunityStatusInput input,CancellationToken ct){
        await using var tx=await Lock(ct,"post:"+id);var p=await Get(user,id,true,ct);Version(p.ConcurrencyVersion,input.ConcurrencyVersion);
        var allowed=input.Status==CommunityStatus.Archived&&p.Status!=CommunityStatus.Archived ||
            p.Status==CommunityStatus.Active&&input.Status==CommunityStatus.Resolved&&p.PostType is >=CommunityPostType.AskCommunity and <=CommunityPostType.FoundItem ||
            p.Status==CommunityStatus.Resolved&&input.Status==CommunityStatus.Active;
        if(!allowed)throw Conflict("This status change is not allowed.");
        p.Status=input.Status;p.ConcurrencyVersion=Guid.NewGuid();
        if(p.Status==CommunityStatus.Resolved)p.ResolvedAt=clock.GetUtcNow();
        if(p.Status==CommunityStatus.Active)p.ResolvedAt=null;
        if(p.Status==CommunityStatus.Archived)p.ArchivedAt=clock.GetUtcNow();
        await Save(ct);if(tx!=null)await tx.CommitAsync(ct);return await View(user,id,ct);
    }
    IQueryable<CommunityCommentDto> CommentViews(IQueryable<CommunityComment> query,Guid user)=>query.Select(c=>new CommunityCommentDto(
        c.Id,c.ParentCommentId,c.IsArchived?null:c.Content,c.IsArchived?null:c.Author.ResidentProfile!=null?c.Author.ResidentProfile.FullName:"Resident",
        c.AuthorUserId==user,c.IsArchived,c.CreatedAt,c.UpdatedAt,c.ConcurrencyVersion,db.CommunityComments.Count(r=>r.ParentCommentId==c.Id)));
    public async Task<CommunityPage<CommunityCommentDto>> Comments(Guid user,Guid id,Guid? parent,int page,int pageSize,CancellationToken ct){
        await Get(user,id,false,ct);
        if(page is <1 or >10000 || pageSize is <1 or >50)throw Invalid("Invalid page.");
        if(parent.HasValue&&!await db.CommunityComments.AnyAsync(c=>c.Id==parent&&c.CommunityPostId==id&&c.ParentCommentId==null,ct))throw Missing();
        var q=db.CommunityComments.AsNoTracking().Where(c=>c.CommunityPostId==id&&c.ParentCommentId==parent);
        var count=await q.CountAsync(ct);
        return new(await CommentViews(q.OrderBy(c=>c.CreatedAt).ThenBy(c=>c.Id).Skip((page-1)*pageSize).Take(pageSize),user).ToListAsync(ct),count,page,pageSize);
    }
    public async Task<CommunityCommentDto> Comment(Guid user,Guid id,CommunityCommentInput input,CancellationToken ct){
        Key(input.ClientRequestId);var content=Text(input.Content,1000);var hash=Hash(new{id,input.ParentCommentId,content});
        await using var tx=await Lock(ct,"comment:"+user+":"+input.ClientRequestId,"post:"+id);var p=await Get(user,id,false,ct);
        var old=await db.CommunityComments.SingleOrDefaultAsync(c=>c.AuthorUserId==user&&c.ClientRequestId==input.ClientRequestId,ct);
        if(old!=null){if(old.RequestHash!=hash)throw Conflict("This request was already used for different content.");return await CommentViews(db.CommunityComments.Where(c=>c.Id==old.Id),user).SingleAsync(ct);}
        Active(p);
        if(input.ParentCommentId.HasValue&&!await db.CommunityComments.AnyAsync(c=>c.Id==input.ParentCommentId&&c.CommunityPostId==id&&c.ParentCommentId==null&&!c.IsArchived,ct))throw Invalid("Reply to an existing top-level comment.");
        var comment=new CommunityComment {Id=Guid.NewGuid(),CommunityPostId=id,AuthorUserId=user,ParentCommentId=input.ParentCommentId,Content=content,CreatedAt=clock.GetUtcNow(),UpdatedAt=clock.GetUtcNow(),ClientRequestId=input.ClientRequestId,RequestHash=hash};
        comment.UpdatedAt=comment.CreatedAt;db.Add(comment);await Save(ct);if(tx!=null)await tx.CommitAsync(ct);
        return await CommentViews(db.CommunityComments.Where(c=>c.Id==comment.Id),user).SingleAsync(ct);
    }
    public async Task<CommunityCommentDto> EditComment(Guid user,Guid id,Guid commentId,CommunityCommentEdit input,bool archive,CancellationToken ct){
        await using var tx=await Lock(ct,"post:"+id);var p=await Get(user,id,false,ct);
        if(p.Status==CommunityStatus.Archived)throw Conflict("Archived posts cannot be changed.");
        var c=await db.CommunityComments.SingleOrDefaultAsync(c=>c.Id==commentId&&c.CommunityPostId==id&&c.AuthorUserId==user,ct)??throw Missing();
        Version(c.ConcurrencyVersion,input.ConcurrencyVersion);
        if(c.IsArchived)throw Conflict("This comment is already removed.");
        if(archive)c.IsArchived=true;else{Active(p);c.Content=Text(input.Content,1000);}
        c.UpdatedAt=clock.GetUtcNow();c.ConcurrencyVersion=Guid.NewGuid();await Save(ct);if(tx!=null)await tx.CommitAsync(ct);
        return await CommentViews(db.CommunityComments.Where(c=>c.Id==commentId),user).SingleAsync(ct);
    }
    public async Task<CommunityLikeDto> Like(Guid user,Guid id,bool like,CancellationToken ct){
        await using var tx=await Lock(ct,"post:"+id);var p=await Get(user,id,false,ct);if(p.Status==CommunityStatus.Archived)throw Conflict("Archived posts cannot be liked.");
        var old=await db.CommunityPostReactions.SingleOrDefaultAsync(r=>r.CommunityPostId==id&&r.UserId==user,ct);
        if(like&&old==null)db.Add(new CommunityPostReaction {Id=Guid.NewGuid(),CommunityPostId=id,UserId=user,CreatedAt=clock.GetUtcNow()});
        if(!like&&old!=null)db.Remove(old);
        await Save(ct);var count=await db.CommunityPostReactions.CountAsync(r=>r.CommunityPostId==id,ct);if(tx!=null)await tx.CommitAsync(ct);
        return new(count,like);
    }
    public async Task<CommunityReportReceipt> Report(Guid user,Guid id,Guid? commentId,CommunityReportInput input,CancellationToken ct){
        if(!Enum.IsDefined(input.Reason)||(input.Description?.Length??0)>1000)throw Invalid("Choose a report reason and up to 1000 characters.");
        await using var tx=await Lock(ct,"post:"+id);var p=await Get(user,id,false,ct);if(p.Status==CommunityStatus.Archived)throw Missing();
        if(commentId.HasValue&&!await db.CommunityComments.AnyAsync(c=>c.Id==commentId&&c.CommunityPostId==id&&!c.IsArchived,ct))throw Missing();
        var postId=commentId.HasValue?(Guid?)null:id;
        var report=await db.CommunityContentReports.SingleOrDefaultAsync(r=>r.ReporterUserId==user&&r.CommunityPostId==postId&&r.CommunityCommentId==commentId,ct);
        if(report==null){report=new CommunityContentReport {Id=Guid.NewGuid(),ReporterUserId=user,CommunityPostId=postId,CommunityCommentId=commentId,Reason=input.Reason,Description=input.Description?.Trim(),CreatedAt=clock.GetUtcNow()};db.Add(report);await Save(ct);}
        if(tx!=null)await tx.CommitAsync(ct);
        return new(report.Id,"Report received privately. Reporting does not automatically remove content.");
    }
}
