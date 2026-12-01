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

/// <summary>A place revealed to the seeker after acceptance.</summary>
public record RevealedLocationDto(string Description, double Lat, double Lng);

/// <summary>Result of accepting a request (BE2-09).</summary>
public record AcceptedRequestDto(int RequestId, int ListingId, int ChatThreadId, int DeclinedOthers);

/// <summary>Where and how the handover happens, for an accepted request (FR-015, FR-025).</summary>
public record HandoverInfoDto(
    int RequestId,
    int ListingId,
    int ChatThreadId,
    HandoverMethod Method,
    RevealedLocationDto? Location,
    string? Code = null);