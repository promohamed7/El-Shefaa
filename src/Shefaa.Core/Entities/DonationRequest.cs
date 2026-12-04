using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>ENT-012 DonationRequest: a seeker's request for a donation listing (FR-020, FR-023).</summary>
public class DonationRequest : IEntity
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public DonationListing? Listing { get; set; }

    /// <summary>Requesting user (ApplicationUser.Id).</summary>
    public string SeekerId { get; set; } = string.Empty;

    /// <summary>Set when the request is made on behalf of a dependent (FR-008).</summary>
    public int? DependentId { get; set; }

    public int Quantity { get; set; }

    public string? Message { get; set; }

    /// <summary>Private prescription photo, required for prescription-only categories (FR-020).</summary>
    public string? PrescriptionUrl { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    /// <summary>Used for the cooldown between requests (FR-023).</summary>
    public DateTime CreatedAt { get; set; }
}