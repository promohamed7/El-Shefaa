using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Donation listings (BE2-02) ----

/// <summary>Data for a new donation. Medicine listings set MedicineId, equipment listings set EquipmentTypeId.</summary>
public record CreateListingRequest(
    ListingType ListingType,
    int? MedicineId,
    int? EquipmentTypeId,
    int Quantity,
    DateOnly? ExpiryDate,
    string Condition,
    string Location,
    double LocationLat,
    double LocationLng,
    string District,
    string Governorate,
    HandoverMethod HandoverMethod,
    int? PartnerId);

/// <summary>Editable fields of an existing listing. The item itself (medicine or equipment) cannot change.</summary>
public record UpdateListingRequest(
    int Quantity,
    DateOnly? ExpiryDate,
    string Condition,
    string Location,
    double LocationLat,
    double LocationLng,
    string District,
    string Governorate,
    HandoverMethod HandoverMethod,
    int? PartnerId);

/// <summary>A listing as its donor sees it (includes the exact location).</summary>
public record ListingDto(
    int Id,
    ListingType ListingType,
    int? MedicineId,
    int? EquipmentTypeId,
    string ItemName,
    int Quantity,
    DateOnly? ExpiryDate,
    string Condition,
    string Location,
    double LocationLat,
    double LocationLng,
    string District,
    string Governorate,
    HandoverMethod HandoverMethod,
    int? PartnerId,
    ListingStatus Status,
    bool IsPharmacyVerified,
    DateTime CreatedAt,
    IReadOnlyList<string> ImageUrls);

/// <summary>The donor's impact counter (FR-009 history).</summary>
public record DonorImpactDto(int Completed, int Active, int Total);

/// <summary>An uploaded image handed from the API to the service.</summary>
public record ImageUpload(Stream Content, string ContentType, long Length);

/// <summary>A listing as other users see it: district and an area rounded to about 1 km, never the exact address or coordinates (FR-014).</summary>
public record PublicListingDto(
    int Id,
    ListingType ListingType,
    int? MedicineId,
    int? EquipmentTypeId,
    string ItemName,
    int Quantity,
    DateOnly? ExpiryDate,
    string Condition,
    string District,
    string Governorate,
    HandoverMethod HandoverMethod,
    bool IsPharmacyVerified,
    DateTime CreatedAt,
    double? DistanceKm,
    IReadOnlyList<string> ImageUrls,
    double AreaLat,
    double AreaLng);


/// <summary>How search results are ordered (BE2-06).</summary>
public enum ListingSort
{
    Newest,
    Nearest,
    ExpirySoonest
}

/// <summary>Search filters for available listings (BE2-06).</summary>
public record SearchListingsRequest(
    string? Query,
    int? CategoryId,
    ListingType? ListingType,
    double? Lat,
    double? Lng,
    double? RadiusKm,
    ListingSort Sort,
    int Page,
    int PageSize,
    int? EquipmentTypeId = null);