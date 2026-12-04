using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Utilities;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class MarketplaceService(AppDbContext db, TimeProvider clock, IConfiguration configuration)
{
    public static AppException Invalid(string message) => new(400,"INVALID_INPUT",message);
    public static AppException Missing() => new(404,"NOT_FOUND","Listing could not be found.");
    public static AppException Conflict() => new(409,"LISTING_CHANGED","This listing changed. Refresh before trying again.");
    public MarketplaceStatus Effective(MarketplaceListing x) =>
        x.Status is MarketplaceStatus.Active or MarketplaceStatus.Reserved && x.ExpiresAt <= clock.GetUtcNow() ? MarketplaceStatus.Expired : x.Status;
    IQueryable<MarketplaceListing> Rows => db.Set<MarketplaceListing>().Include(x=>x.Category).Include(x=>x.Owner).ThenInclude(x=>x.ResidentProfile).Include(x=>x.Images);
    public Task<List<MarketplaceCategory>> Categories(CancellationToken ct) => db.Set<MarketplaceCategory>().AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.DisplayOrder).ToListAsync(ct);
    public MarketplaceDto View(MarketplaceListing x, Guid resident) => new(x.Id,x.ListingType,x.CategoryId,x.Category.Name,x.Title,x.Description,x.Price,x.IsNegotiable,x.ItemCondition,x.ExpectedExchangeItem,x.ContactNumber,x.WhatsAppNumber,x.ContactPreference,Effective(x),x.PublishedAt,x.ExpiresAt,x.CompletedAt,x.Owner.ResidentProfile?.FullName ?? "Resident",x.OwnerResidentId==resident,x.Version,x.Images.OrderBy(i=>i.DisplayOrder).Select(i=>new MarketplaceImageDto(i.Id,i.DisplayOrder,$"/api/v1/marketplace/listings/{x.Id}/images/{i.Id}")).ToList());
    public async Task<MarketplaceListing> Get(Guid resident, Guid id, bool own, CancellationToken ct)
    {
        var x = await Rows.FirstOrDefaultAsync(x=>x.Id==id,ct) ?? throw Missing();
        if (own ? x.OwnerResidentId!=resident : x.OwnerResidentId!=resident && Effective(x) is not (MarketplaceStatus.Active or MarketplaceStatus.Reserved)) throw Missing();
        return x;
    }
    public async Task<MarketplacePage> Browse(Guid resident, MarketplaceQuery input, bool mine, CancellationToken ct)
    {
        if (input.Page is <1 or >10000 || input.PageSize is <1 or >50 || input.MinPrice<0 || input.MaxPrice<0 || input.MinPrice>input.MaxPrice ||
            input.Sort is not ("newest" or "price-asc" or "price-desc") ||
            input.ListingType.HasValue && !Enum.IsDefined(input.ListingType.Value) || input.Condition.HasValue && !Enum.IsDefined(input.Condition.Value) ||
            input.Status.HasValue && !Enum.IsDefined(input.Status.Value)) throw Invalid("Invalid filter.");
        var now=clock.GetUtcNow();
        var q=Rows.AsNoTracking();
        if(mine) q=q.Where(x=>x.OwnerResidentId==resident);
        else q=q.Where(x=>(x.Status==MarketplaceStatus.Active || x.Status==MarketplaceStatus.Reserved) && x.ExpiresAt>now);
        if(mine && input.Status.HasValue) {
            var s=input.Status.Value;
            q=s==MarketplaceStatus.Expired ? q.Where(x=>x.Status==s || (x.Status==MarketplaceStatus.Active || x.Status==MarketplaceStatus.Reserved) && x.ExpiresAt<=now)
                : q.Where(x=>x.Status==s && (s!=MarketplaceStatus.Active && s!=MarketplaceStatus.Reserved || x.ExpiresAt>now));
        }
        if(!string.IsNullOrWhiteSpace(input.Q)) {var term=input.Q.Trim().ToLowerInvariant(); q=q.Where(x=>x.Title.ToLower().Contains(term)||x.Description.ToLower().Contains(term));}
        if(input.CategoryId.HasValue) q=q.Where(x=>x.CategoryId==input.CategoryId);
        if(input.ListingType.HasValue) q=q.Where(x=>x.ListingType==input.ListingType);
        if(input.Condition.HasValue) q=q.Where(x=>x.ItemCondition==input.Condition);
        if(input.MinPrice.HasValue) q=q.Where(x=>x.Price>=input.MinPrice);
        if(input.MaxPrice.HasValue) q=q.Where(x=>x.Price<=input.MaxPrice);
        int total=await q.CountAsync(ct);
        var sorted=input.Sort switch {
            "price-asc"=>q.OrderBy(x=>x.Price==null).ThenBy(x=>x.Price).ThenByDescending(x=>x.PublishedAt).ThenBy(x=>x.Id),
            "price-desc"=>q.OrderBy(x=>x.Price==null).ThenByDescending(x=>x.Price).ThenByDescending(x=>x.PublishedAt).ThenBy(x=>x.Id),
            _=>q.OrderByDescending(x=>x.PublishedAt).ThenBy(x=>x.Id)
        };
        return new((await sorted.Skip((input.Page-1)*input.PageSize).Take(input.PageSize).ToListAsync(ct)).Select(x=>View(x,resident)).ToList(),total,input.Page,input.PageSize);
    }
    public void CheckVersion(MarketplaceListing x, Guid? version) { if(version!=x.Version) throw Conflict(); }
    public void Editable(MarketplaceListing x) { if(Effective(x) is not (MarketplaceStatus.Active or MarketplaceStatus.Reserved)) throw Invalid("Only active or reserved listings can be edited."); }
    public async Task Save(MarketplaceListing x,CancellationToken ct) {
        x.UpdatedAt=clock.GetUtcNow(); x.Version=Guid.NewGuid();
        try { await db.SaveChangesAsync(ct); } catch(DbUpdateConcurrencyException) { throw Conflict(); }
    }
    int Days => Math.Clamp(int.TryParse(configuration["Marketplace:ExpiryDays"], out var days) ? days : 30,1,365);
    public async Task<MarketplaceDto> Create(Guid resident,MarketplaceInput input,CancellationToken ct) {
        var now=clock.GetUtcNow();
        var x=new MarketplaceListing {Id=Guid.NewGuid(),OwnerResidentId=resident,Owner=await db.Users.Include(u=>u.ResidentProfile).SingleAsync(u=>u.Id==resident,ct),Status=MarketplaceStatus.Active,CreatedAt=now,PublishedAt=now,ExpiresAt=now.AddDays(Days)};
        await Apply(x,input,ct); db.Add(x); await Save(x,ct); return View(x,resident);
    }
    public async Task<MarketplaceDto> Update(Guid resident,Guid id,MarketplaceInput input,CancellationToken ct) {
        var x=await Get(resident,id,true,ct); CheckVersion(x,input.Version); Editable(x); await Apply(x,input,ct); await Save(x,ct); return View(x,resident);
    }
    public async Task<MarketplaceDto> Status(Guid resident,Guid id,MarketplaceStatusInput input,bool renew,CancellationToken ct) {
        var x=await Get(resident,id,true,ct); CheckVersion(x,input.Version); var old=Effective(x);
        if(renew) {
            if(old!=MarketplaceStatus.Expired) throw Invalid("Only expired listings can be renewed.");
            x.Status=MarketplaceStatus.Active; x.PublishedAt=clock.GetUtcNow(); x.ExpiresAt=x.PublishedAt.AddDays(Days);
        } else {
            bool allowed=input.Status==MarketplaceStatus.Archived && old!=MarketplaceStatus.Archived ||
                old==MarketplaceStatus.Active && input.Status is MarketplaceStatus.Reserved or MarketplaceStatus.Completed ||
                old==MarketplaceStatus.Reserved && input.Status is MarketplaceStatus.Active or MarketplaceStatus.Completed;
            if(!allowed) throw Invalid("This status change is not allowed.");
            x.Status=input.Status;
            if(x.Status==MarketplaceStatus.Completed) x.CompletedAt=clock.GetUtcNow();
        }
        await Save(x,ct); return View(x,resident);
    }
    async Task Apply(MarketplaceListing x,MarketplaceInput input,CancellationToken ct) {
        if(!Enum.IsDefined(input.ListingType)||!Enum.IsDefined(input.ContactPreference)||input.ItemCondition.HasValue&&!Enum.IsDefined(input.ItemCondition.Value)) throw Invalid("Choose a valid listing type, condition and contact preference.");
        var title=input.Title?.Trim() ?? ""; var description=input.Description?.Trim() ?? "";
        if(title.Length is <2 or >120 || description.Length is <5 or >3000) throw Invalid("Enter a title (2–120 characters) and description (5–3000 characters).");
        if(input.Price is <0 or >9999999999.99m || input.Price.HasValue && decimal.Round(input.Price.Value,2)!=input.Price) throw Invalid("Enter a valid price with up to two decimal places.");
        if(input.ListingType==MarketplaceType.ForSale && !(input.Price>0)) throw Invalid("Sale price must be greater than zero.");
        if(input.ListingType!=MarketplaceType.LookingToBuy && input.ItemCondition==null) throw Invalid("Choose the item condition.");
        var exchange=input.ExpectedExchangeItem?.Trim();
        if(input.ListingType==MarketplaceType.Exchange && (string.IsNullOrEmpty(exchange)||exchange.Length>1000)) throw Invalid("Describe the expected exchange item.");
        x.Category=await db.Set<MarketplaceCategory>().SingleOrDefaultAsync(c=>c.Id==input.CategoryId && c.IsActive,ct) ?? throw Invalid("Choose an active category.");
        x.CategoryId=input.CategoryId; x.Title=title; x.Description=description; x.ListingType=input.ListingType;
        x.Price=input.ListingType==MarketplaceType.GiveAway ? 0 : input.Price;
        x.IsNegotiable=input.ListingType==MarketplaceType.ForSale && input.IsNegotiable;
        x.ItemCondition=input.ItemCondition; x.ExpectedExchangeItem=input.ListingType==MarketplaceType.Exchange ? exchange : null;
        x.ContactNumber=PhoneNumberNormalizer.NormalizeToE164(string.IsNullOrWhiteSpace(input.ContactNumber)?x.Owner.MobileNumber:input.ContactNumber) ?? throw Invalid("Enter a valid contact mobile.");
        x.WhatsAppNumber=input.ContactPreference==ContactPreference.Call ? null :
            PhoneNumberNormalizer.NormalizeToE164(string.IsNullOrWhiteSpace(input.WhatsAppNumber)?x.ContactNumber:input.WhatsAppNumber) ?? throw Invalid("Enter a valid WhatsApp mobile.");
        x.ContactPreference=input.ContactPreference;
    }
}
