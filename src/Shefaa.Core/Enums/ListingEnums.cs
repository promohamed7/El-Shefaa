namespace Shefaa.Core.Enums;

/// <summary>What a donation listing offers (UC-003).</summary>
public enum ListingType
{
    Medicine,
    Equipment
}

/// <summary>How the donated item reaches the recipient (FR-015).</summary>
public enum HandoverMethod
{
    InPerson,
    Pickup,
    PartnerPharmacy
}

/// <summary>Listing state (FR-024, FR-016, D-04).</summary>
public enum ListingStatus
{
    Available,
    Requested,
    Reserved,
    AwaitingVerification,
    Completed,
    Cancelled,
    Expired,
    Paused
}

/// <summary>What a listing photo shows (FR-009).</summary>
public enum ListingImageType
{
    Pack,
    ExpiryLabel
}