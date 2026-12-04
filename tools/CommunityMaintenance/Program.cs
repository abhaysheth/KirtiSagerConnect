using System.Text.Json;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

// Local owner-operated maintenance only. No HTTP endpoint; connection credentials stay in the environment.
try {
    var connection=Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")??throw new InvalidOperationException("Supply the private database connection in the environment.");
    await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options);
    if(args.Length==1&&args[0]=="list"){
        var reports=await db.CommunityContentReports.AsNoTracking().Where(r=>r.ReviewedAt==null).OrderBy(r=>r.CreatedAt).Take(50)
            .Select(r=>new{r.Id,r.CommunityPostId,r.CommunityCommentId,r.Reason,r.Description,r.CreatedAt}).ToListAsync();
        Console.WriteLine(JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
        return 0;
    }
    if(args.Length!=3||args[0] is not ("archive" or "close")||!Guid.TryParse(args[1],out var reportId)){
        Console.Error.WriteLine("Usage: list | archive REPORT_UUID NOTE_FILE | close REPORT_UUID NOTE_FILE");return 2;
    }
    var note=(await File.ReadAllTextAsync(args[2])).Trim();
    if(note.Length is <1 or >1000)throw new InvalidOperationException("Review note must contain 1–1000 characters.");
    var report=await db.CommunityContentReports.SingleOrDefaultAsync(r=>r.Id==reportId)??throw new InvalidOperationException("Report not found.");
    var postId=report.CommunityPostId??await db.CommunityComments.Where(c=>c.Id==report.CommunityCommentId).Select(c=>c.CommunityPostId).SingleAsync();
    var service=new CommunityService(db,TimeProvider.System);
    await using var tx=await service.Lock(default,"post:"+postId);
    await db.Entry(report).ReloadAsync();
    if(report.ReviewedAt!=null)throw new InvalidOperationException("Report has already been reviewed.");
    if(args[0]=="archive"){
        if(report.CommunityCommentId.HasValue){
            var comment=await db.CommunityComments.SingleAsync(c=>c.Id==report.CommunityCommentId);
            comment.IsArchived=true;comment.UpdatedAt=DateTimeOffset.UtcNow;comment.ConcurrencyVersion=Guid.NewGuid();
        }else{
            var post=await db.CommunityPosts.SingleAsync(p=>p.Id==postId);
            post.Status=CommunityStatus.Archived;post.ArchivedAt??=DateTimeOffset.UtcNow;post.ConcurrencyVersion=Guid.NewGuid();
        }
    }
    report.ReviewedAt=DateTimeOffset.UtcNow;report.ResolutionNote=args[0]+": "+note;
    if(report.ResolutionNote.Length>1000)throw new InvalidOperationException("Review note is too long.");
    await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
    Console.WriteLine("Report reviewed. Records and image references retained.");return 0;
}
catch(Exception){
    Console.Error.WriteLine("Maintenance failed. Check arguments, private configuration and database availability. No credentials are printed.");return 1;
}
