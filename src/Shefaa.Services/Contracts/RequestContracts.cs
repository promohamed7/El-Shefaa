using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Donation requests (BE2-08) ----

/// <summary>What a seeker sends to request a listing.</summary>
public record CreateRequestInput(int Quantity, string? Message, int? DependentId);

/// <summary>A request as its seeker sees it.</summary>
public record RequestDto(
    int Id,
    int ListingId,
    string ItemName,
    int Quantity,
    string? Message,
    int? DependentId,
    bool HasPrescription,
    RequestStatus Status,
    DateTime CreatedAt);

/// <summary>A request as the donor sees it on their listing.</summary>
public record IncomingRequestDto(
    int Id,
    string SeekerName,
    decimal SeekerTrustScore,
    int Quantity,
    string? Message,
    string? DependentName,
    bool HasPrescription,
    RequestStatus Status,
    DateTime CreatedAt);

/// <summary>A stored prescription photo, ready to be sent back.</summary>
public record PrescriptionFile(Stream Content, string ContentType);