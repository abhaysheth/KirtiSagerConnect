using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using KirtiSagerConnect.Core.Entities;

namespace KirtiSagerConnect.Core.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record MarketplaceInput(
    MarketplaceType ListingType, Guid CategoryId,
    [Required, StringLength(120, MinimumLength = 2)] string Title,
    [Required, StringLength(3000, MinimumLength = 5)] string Description,
    decimal? Price, bool IsNegotiable, ItemCondition? ItemCondition,
    [MaxLength(1000)] string? ExpectedExchangeItem,
    [MaxLength(30)] string? ContactNumber, [MaxLength(30)] string? WhatsAppNumber,
    ContactPreference ContactPreference = ContactPreference.Both, Guid? Version = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record MarketplaceStatusInput(MarketplaceStatus Status, Guid Version);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record MarketplaceVersionInput(Guid Version);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record MarketplaceImageOrder(Guid[] ImageIds, Guid Version);
public record MarketplaceImageDto(Guid Id, int DisplayOrder, string Url);
public record MarketplaceDto(Guid Id, MarketplaceType ListingType, Guid CategoryId, string Category,
    string Title, string Description, decimal? Price, bool IsNegotiable, ItemCondition? ItemCondition,
    string? ExpectedExchangeItem, string ContactNumber, string? WhatsAppNumber, ContactPreference ContactPreference,
    MarketplaceStatus Status, DateTimeOffset PublishedAt, DateTimeOffset ExpiresAt, DateTimeOffset? CompletedAt,
    string OwnerName, bool IsOwner, Guid Version, IReadOnlyList<MarketplaceImageDto> Images);
public record MarketplacePage(IReadOnlyList<MarketplaceDto> Items, int Total, int Page, int PageSize);
public class MarketplaceQuery
{
    [MaxLength(120)] public string? Q { get; set; }
    public Guid? CategoryId { get; set; }
    public MarketplaceType? ListingType { get; set; }
    public ItemCondition? Condition { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public MarketplaceStatus? Status { get; set; }
    public string Sort { get; set; } = "newest";
    [Range(1,10000)] public int Page { get; set; } = 1;
    [Range(1,50)] public int PageSize { get; set; } = 12;
}
