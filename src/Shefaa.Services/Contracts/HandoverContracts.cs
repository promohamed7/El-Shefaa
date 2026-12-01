using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Handover confirmation (BE2-12) ----

/// <summary>The 4-digit code the seeker shows at the handover.</summary>
public record ConfirmHandoverInput(string Code);

/// <summary>A reserved listing waiting at (or on its way to) a partner pharmacy.</summary>
public record PartnerHandoverDto(
    int ListingId,
    int RequestId,
    string ItemName,
    int Quantity,
    DateOnly? ExpiryDate,
    ListingStatus Status,
    string SeekerName);