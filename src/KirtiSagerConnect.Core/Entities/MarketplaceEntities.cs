namespace KirtiSagerConnect.Core.Entities;

public enum MarketplaceType { ForSale = 1, GiveAway, LookingToBuy, Exchange }
public enum ItemCondition { New = 1, LikeNew, Good, Fair }
public enum ContactPreference { Call = 1, WhatsApp, Both }
public enum MarketplaceStatus { Active = 1, Reserved, Completed, Expired, Archived }

public class MarketplaceCategory
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
public class MarketplaceListing
{
    public Guid Id { get; set; }
    public Guid OwnerResidentId { get; set; }
    public User Owner { get; set; } = null!;
    public MarketplaceType ListingType { get; set; }
    public Guid CategoryId { get; set; }
    public MarketplaceCategory Category { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal? Price { get; set; }
    public bool IsNegotiable { get; set; }
    public ItemCondition? ItemCondition { get; set; }
    public string? ExpectedExchangeItem { get; set; }
    public string ContactNumber { get; set; } = "";
    public string? WhatsAppNumber { get; set; }
    public ContactPreference ContactPreference { get; set; }
    public MarketplaceStatus Status { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public List<MarketplaceListingImage> Images { get; set; } = [];
}
public class MarketplaceListingImage
{
    public Guid Id { get; set; }
    public Guid MarketplaceListingId { get; set; }
    public string StorageKey { get; set; } = "";
    public string ContentType { get; set; } = "image/jpeg";
    public long FileSize { get; set; }
    public int DisplayOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
