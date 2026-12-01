using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>ENT-010 DonationListing: a medicine or equipment donation (FR-009, FR-010).</summary>
public class DonationListing : IEntity
{
    public int Id { get; set; }

    /// <summary>Donor user (ApplicationUser.Id).</summary>
    public string DonorId { get; set; } = string.Empty;

    public ListingType ListingType { get; set; }

    /// <summary>Catalog medicine. Set only for medicine listings.</summary>
    public int? MedicineId { get; set; }

    public Medicine? Medicine { get; set; }

    /// <summary>Equipment type. Set only for equipment listings.</summary>
    public int? EquipmentTypeId { get; set; }

    public EquipmentType? EquipmentType { get; set; }

    public int Quantity { get; set; }

    /// <summary>Expiry date. Required for medicine listings (FR-011).</summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>Sealed or intact strip for medicine, or the equipment condition.</summary>
    public string Condition { get; set; } = string.Empty;

    /// <summary>Exact pickup address. Never shown publicly (FR-014).</summary>
    public string Location { get; set; } = string.Empty;

    public double LocationLat { get; set; }

    public double LocationLng { get; set; }

    /// <summary>Public district shown in search results (FR-014).</summary>
    public string District { get; set; } = string.Empty;

    public string Governorate { get; set; } = string.Empty;

    public HandoverMethod HandoverMethod { get; set; }

    /// <summary>Partner pharmacy for partner handover (PartnerProfile.Id).</summary>
    public int? PartnerId { get; set; }

    public ListingStatus Status { get; set; } = ListingStatus.Available;

    /// <summary>Pharmacy Verified badge (FR-029).</summary>
    public bool IsPharmacyVerified { get; set; }

    /// <summary>4-digit handover confirmation code (FR-027).</summary>
    public string? HandoverCode { get; set; }


    /// <summary>Wrong codes entered so far. After 5 the handover is locked (FR-027).</summary>
    public int HandoverFailedAttempts { get; set; }

    /// <summary>When the listing was reserved, used for the reservation timeout (FR-028).</summary>
    public DateTime? ReservedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<ListingImage> Images { get; set; } = [];
}