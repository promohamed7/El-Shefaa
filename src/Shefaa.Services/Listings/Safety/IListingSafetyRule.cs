using Shefaa.Core.Enums;

namespace Shefaa.Services.Listings.Safety;

/// <summary>What the safety rules look at when a listing is created or edited.</summary>
public record ListingSafetyContext(
    ListingType ListingType,
    int? MedicineId,
    DateOnly? ExpiryDate,
    HandoverMethod HandoverMethod,
    int? PartnerId);

/// <summary>One donation safety rule (Strategy pattern, BE2-03). Returns a message when the listing breaks the rule, otherwise null.</summary>
public interface IListingSafetyRule
{
    Task<string?> CheckAsync(ListingSafetyContext context, CancellationToken ct = default);
}

/// <summary>Settings for the safety rules.</summary>
public class SafetyOptions
{
    /// <summary>A medicine must expire later than today plus this many days (FR-011).</summary>
    public int MinExpiryDays { get; set; } = 60;
}