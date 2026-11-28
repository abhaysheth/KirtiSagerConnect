using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Utilities;
using KirtiSagerConnect.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KirtiSagerConnect.Infrastructure.Services;

public sealed class DirectoryService(AppDbContext db, TimeProvider clock)
{
    private static readonly string[] BusinessCategories = ["food", "retail", "professional-services", "home-services", "other"];
    private static readonly string[] VendorCategories = ["plumbing", "electrical", "cleaning", "appliance-repair", "other"];

    private static readonly string[] JobProfessions = ["IT", "Advocate", "Doctor", "Mechanic", "Teacher", "Engineer", "Finance", "Other"];
    private static Listing ViewOf(BusinessListing b) => new(b.Id, b.ListingType, b.Name, b.Category, b.JobTitle, b.CompanyName, b.JobProfession, b.Mobile, b.Address, b.Description, b.Active);
    private static string Category(string? value, string[] allowed) =>
        allowed.Contains(value) ? value! : throw Invalid("Choose a valid category.");
    private static string Phone(string? value) =>
        PhoneNumberNormalizer.NormalizeToE164(value) ?? throw Invalid("Enter a valid mobile number.");
    private static AppException Invalid(string message) => new(400, "INVALID_INPUT", message);
    private static AppException Missing() => new(404, "NOT_FOUND", "Listing could not be found.");
    private static int Offset(int page) => page is >= 1 and <= 10000 ? (page - 1) * 20 : throw Invalid("Invalid page.");

    public async Task<IEnumerable<Listing>> Businesses(string? q, string? category, int page = 1)
    {
        var query = db.Businesses.AsNoTracking().Where(b => b.Active);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(b => b.Name.ToLower().Contains(term) || b.Description.ToLower().Contains(term));
        }
        if (!string.IsNullOrEmpty(category)) query = query.Where(b => b.Category == category);
        return (await query.OrderBy(b => b.Name).ThenBy(b => b.Id).Skip(Offset(page)).Take(20).ToListAsync()).Select(ViewOf);
    }

    public async Task<IEnumerable<Listing>> Mine(Guid resident) => (await db.Businesses.AsNoTracking().Where(b => b.OwnerId == resident)
        .OrderBy(b => b.Name).ToListAsync()).Select(ViewOf);

    public async Task<Listing> Business(Guid resident, Guid id) => ViewOf(await db.Businesses.FirstOrDefaultAsync(b =>
        b.Id == id && (b.Active || b.OwnerId == resident)) ?? throw Missing());

    public async Task<Listing> Create(Guid resident, BusinessEdit input)
    {
        var item = new BusinessListing { OwnerId = resident, Name = "", Category = "", Mobile = "", CreatedAt = clock.GetUtcNow() };
        if (input.Active == false) throw Invalid("New listings are published immediately.");
        Apply(item, input);
        db.Businesses.Add(item);
        await db.SaveChangesAsync();
        return ViewOf(item);
    }

    public async Task<Listing> Update(Guid resident, Guid id, BusinessEdit input)
    {
        var item = await db.Businesses.FirstOrDefaultAsync(b => b.Id == id && b.OwnerId == resident) ?? throw Missing();
        Apply(item, input);
        await db.SaveChangesAsync();
        return ViewOf(item);
    }

    private void Apply(BusinessListing item, BusinessEdit input)
    {
        item.ListingType = Category(input.ListingType ?? item.ListingType, ["Business", "Job", "Other"]);
        item.JobTitle = item.ListingType == "Job" ? (input.JobTitle ?? item.JobTitle)?.Trim() : null;
        item.CompanyName = item.ListingType == "Job" ? (input.CompanyName ?? item.CompanyName)?.Trim() : null;
        item.JobProfession = item.ListingType == "Job" ? Category(input.JobProfession ?? item.JobProfession, JobProfessions) : null;
        if (item.ListingType == "Job" && (string.IsNullOrWhiteSpace(item.JobTitle) || string.IsNullOrWhiteSpace(item.CompanyName)))
            throw Invalid("Enter a job title and company name.");
        item.Name = (input.Name ?? item.Name).Trim();
        if (item.ListingType == "Job") item.Name = item.JobTitle!;
        if (item.Name.Length == 0) throw Invalid("Enter a business name.");
        item.Category = item.ListingType == "Job" ? "professional-services" : Category(input.Category ?? item.Category, BusinessCategories);
        item.Address = item.ListingType == "Business" ? (input.Address ?? item.Address)?.Trim() : null;
        item.Mobile = Phone(input.Mobile ?? item.Mobile);
        item.Description = (input.Description ?? item.Description).Trim();
        item.Active = input.Active ?? item.Active;
        item.UpdatedAt = clock.GetUtcNow();
    }

    private IQueryable<Provider> Providers(IQueryable<Vendor> vendors) => vendors.Select(v =>
        new Provider(v.Id, v.Name, v.Category, v.Mobile, v.Recommendations.Count));

    public async Task<List<Provider>> Vendors(string? q, string? category, int page = 1)
    {
        var query = db.Vendors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(v => v.Name.ToLower().Contains(term));
        }
        if (!string.IsNullOrEmpty(category)) query = query.Where(v => v.Category == category);
        return await Providers(query.OrderBy(v => v.Name).ThenBy(v => v.Id).Skip(Offset(page)).Take(20)).ToListAsync();
    }

    public async Task<Provider> VendorDetails(Guid id) =>
        await Providers(db.Vendors.Where(v => v.Id == id)).SingleOrDefaultAsync() ?? throw Missing();

    public async Task<List<PersonalRecommendation>> MyRecommendations(Guid resident) => await db.VendorRecommendations.Where(r => r.ResidentId == resident)
        .OrderByDescending(r => r.CreatedAt).Select(r => new PersonalRecommendation(r.Id, r.Note,
            new Provider(r.Vendor.Id, r.Vendor.Name, r.Vendor.Category, r.Vendor.Mobile, r.Vendor.Recommendations.Count))).ToListAsync();

    public async Task<RecommendationResult> Recommend(Guid resident, RecommendationInput input, CancellationToken ct)
    {
        var mobile = Phone(input.Mobile);
        var category = Category(input.Category, VendorCategories);
        var name = string.Join(" ", input.Name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (name.Length == 0) throw Invalid("Enter the provider name.");
        var normalized = name.ToUpperInvariant();
        await using var transaction = db.Database.IsNpgsql() ? await db.Database.BeginTransactionAsync(ct) : null;
        if (transaction != null)
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({mobile}, 0))", ct);
        var candidates = await db.Vendors.Where(v => v.Mobile == mobile).OrderBy(v => v.Name).ToListAsync(ct);
        var match = candidates.SingleOrDefault(v => v.NormalizedName == normalized && v.Category == category);
        bool confirmed = match != null && input.VendorId == match.Id && !input.Distinct;
        bool create = input.VendorId == null && match == null && (candidates.Count == 0 || input.Distinct);
        if (!confirmed && !create)
            return new RecommendationResult(null, false, candidates.Select(v => new Candidate(v.Id, v.Name, v.Category)).ToList());
        if (create)
        {
            match = new Vendor { Id = Guid.NewGuid(), Name = name, NormalizedName = normalized, Category = category, Mobile = mobile, CreatedAt = clock.GetUtcNow() };
            db.Vendors.Add(match);
        }
        var vendorId = match!.Id;
        var existing = await db.VendorRecommendations.AnyAsync(r => r.VendorId == vendorId && r.ResidentId == resident, ct);
        if (!existing)
        {
            db.VendorRecommendations.Add(new VendorRecommendation
            {
                VendorId = vendorId,
                ResidentId = resident,
                CreatedAt = clock.GetUtcNow(),
                Note = input.Note?.Trim() ?? ""
            });
            await db.SaveChangesAsync(ct);
        }
        if (transaction != null) await transaction.CommitAsync(ct);
        return new RecommendationResult(vendorId, !existing);
    }
}
