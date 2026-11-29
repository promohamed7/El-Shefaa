using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>ENT-011 ListingImage: a photo of a listing (FR-009). Medicine listings need at least two.</summary>
public class ListingImage : IEntity
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public DonationListing? Listing { get; set; }

    /// <summary>Reference to the stored file (blob URL or storage key).</summary>
    public string FileUrl { get; set; } = string.Empty;

    public ListingImageType ImageType { get; set; }
}