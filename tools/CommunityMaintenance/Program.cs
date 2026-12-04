using System.Text.Json;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Infrastructure.Data;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

// Local owner-operated maintenance only. No HTTP endpoint; connection credentials stay in the environment.
try {
    var connection=Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")??throw new InvalidOperationException("Supply the private database connection in the environment.");
    await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options);
    if(args.Length>0&&args[0]=="activities")
    {
        if(args.Length==2&&args[1]=="list"){
            var rows=await db.ResidentActivityReports.AsNoTracking().Where(r=>r.ReviewedAt==null).OrderBy(r=>r.CreatedAt).ThenBy(r=>r.Id).Take(50)
                .Select(r=>new{r.Id,r.EventId,r.CarpoolListingId,r.Reason,r.Description,r.CreatedAt}).ToListAsync();
            Console.WriteLine(JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));return 0;
        }
        if(args.Length!=4||args[1] is not ("archive" or "close")||!Guid.TryParse(args[2],out var activityReportId)){
            Console.Error.WriteLine("Usage: activities list | activities archive/close REPORT_UUID PRIVATE_NOTE_FILE");return 2;
        }
        var reviewNote=(await File.ReadAllTextAsync(args[3])).Trim();
        if(reviewNote.Length is <1 or >900)throw new InvalidOperationException("Review note must be 1–900 characters.");
        var activityReport=await db.ResidentActivityReports.SingleAsync(r=>r.Id==activityReportId);
        await using var activityTx=await new ActivityLocks(db).Begin(null,activityReport.EventId.HasValue?"event:"+activityReport.EventId:"ride:"+activityReport.CarpoolListingId,default);
        await db.Entry(activityReport).ReloadAsync();if(activityReport.ReviewedAt!=null)throw new InvalidOperationException("Already reviewed.");
        if(args[1]=="archive"){
            if(activityReport.EventId.HasValue){var e=await db.SocietyEvents.SingleAsync(e=>e.Id==activityReport.EventId);e.Status=EventStatus.Archived;e.ArchivedAt=DateTimeOffset.UtcNow;e.ConcurrencyVersion=Guid.NewGuid();}
            else{var r=await db.CarpoolListings.SingleAsync(r=>r.Id==activityReport.CarpoolListingId);r.Status=RideStatus.Archived;r.UpdatedAt=DateTimeOffset.UtcNow;r.ConcurrencyVersion=Guid.NewGuid();}
        }
        activityReport.ReviewedAt=DateTimeOffset.UtcNow;activityReport.ResolutionNote=args[1]+": "+reviewNote;
        await db.SaveChangesAsync();if(activityTx!=null)await activityTx.CommitAsync();Console.WriteLine("Activity report reviewed; history retained.");return 0;
    }
    if (args.Length > 0 && args[0] == "publisher")
    {
        if (args.Length == 2 && args[1] == "list")
        {
            var ids = await db.UserRoles.AsNoTracking()
                .Where(x => x.RoleId == KirtiSagerConnect.Infrastructure.Data.Configurations.RoleIds.NoticePublisher)
                .OrderBy(x => x.UserId).Select(x => x.UserId).ToListAsync();
            Console.WriteLine(JsonSerializer.Serialize(ids));
            return 0;
        }
        if (args.Length != 5 || args[1] is not ("grant" or "revoke") ||
            !Guid.TryParse(args[2], out var targetId) || args[3] != "--reason-file")
        {
            Console.Error.WriteLine("Usage: publisher list | publisher grant/revoke USER_UUID --reason-file PRIVATE_FILE");
            return 2;
        }
        var reason = await File.ReadAllTextAsync(args[4]);
        var actor = Environment.UserDomainName + "\\" + Environment.UserName;
        var changed = await new PublisherPermissionService(db, TimeProvider.System)
            .Change(targetId, args[1] == "grant", actor, reason);
        Console.WriteLine(changed ? "Permission changed and audited." : "Permission unchanged; operation audited.");
        return 0;
    }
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
