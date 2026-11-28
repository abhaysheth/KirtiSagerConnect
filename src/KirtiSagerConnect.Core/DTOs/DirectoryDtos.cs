using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KirtiSagerConnect.Core.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record BusinessEdit(string? ListingType, [MaxLength(120)] string? Name, string? Category,
    [MaxLength(120)] string? JobTitle, [MaxLength(120)] string? CompanyName,
    string? JobProfession, string? Mobile, [MaxLength(240)] string? Address,
    [MaxLength(1000)] string? Description, bool? Active);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RecommendationInput([Required, MaxLength(120)] string Name, [Required] string Category,
    [Required] string Mobile, [MaxLength(500)] string? Note, Guid? VendorId, bool Distinct = false);
public record Listing(Guid Id, string ListingType, string Name, string Category, string? JobTitle,
    string? CompanyName, string? JobProfession, string Mobile, string? Address, string Description, bool Active);
public record Provider(Guid Id, string Name, string Category, string Mobile, int Count);

public record Candidate(Guid Id, string Name, string Category);
public record RecommendationResult(Guid? VendorId, bool Created, IReadOnlyList<Candidate>? Candidates = null);

public record PersonalRecommendation(Guid Id, string Note, Provider Vendor);
