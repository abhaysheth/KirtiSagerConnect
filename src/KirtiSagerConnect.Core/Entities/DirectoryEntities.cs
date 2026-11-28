using System.ComponentModel.DataAnnotations;

namespace KirtiSagerConnect.Core.Entities;

public class BusinessListing
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    [MaxLength(16)] public string ListingType { get; set; } = "Business";
    [MaxLength(120)] public required string Name { get; set; }
    [MaxLength(32)] public required string Category { get; set; }
    [MaxLength(120)] public string? JobTitle { get; set; }
    [MaxLength(120)] public string? CompanyName { get; set; }
    [MaxLength(64)] public string? JobProfession { get; set; }
    [MaxLength(16)] public required string Mobile { get; set; }
    [MaxLength(240)] public string? Address { get; set; }
    [MaxLength(1000)] public string Description { get; set; } = "";
    public bool Active { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public class Vendor
{
    public Guid Id { get; set; }
    [MaxLength(120)] public required string Name { get; set; }
    public required string NormalizedName { get; set; }
    [MaxLength(32)] public required string Category { get; set; }
    [MaxLength(16)] public required string Mobile { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ICollection<VendorRecommendation> Recommendations { get; } = new List<VendorRecommendation>();
}

public class VendorRecommendation
{
    public Guid Id { get; set; }
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public Guid ResidentId { get; set; }
    [MaxLength(500)] public string Note { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
