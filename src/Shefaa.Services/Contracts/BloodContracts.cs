using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Blood donation (BE3-06) ----

/// <summary>Registers the caller as a blood donor, or updates their registration.</summary>
public record RegisterDonorRequest(
    string BloodType,
    string Governorate,
    double Lat,
    double Lng,
    bool IsAvailable,
    DateOnly? LastDonationDate);

/// <summary>The caller's donor registration. <paramref name="CanDonateFrom"/> is when the waiting period ends.</summary>
public record BloodDonorDto(
    string BloodType,
    string Governorate,
    double Lat,
    double Lng,
    bool IsAvailable,
    DateOnly? LastDonationDate,
    DateOnly? CanDonateFrom);

/// <summary>A new blood request at a hospital. Radius defaults to 25 km.</summary>
public record CreateBloodRequest(
    string BloodType,
    int Units,
    string HospitalName,
    string Governorate,
    double Lat,
    double Lng,
    int? RadiusKm,
    NeedUrgency Urgency,
    string? Note);

/// <summary>A blood request as its requester sees it.</summary>
public record BloodRequestDto(
    int Id,
    string BloodType,
    int Units,
    string HospitalName,
    string Governorate,
    int RadiusKm,
    NeedUrgency Urgency,
    string? Note,
    BloodRequestStatus Status,
    int AlertedDonors,
    int ResponsesCount,
    DateTime CreatedAt);

/// <summary>An open request a donor can answer: no requester identity, the hospital and the distance only.</summary>
public record NearbyBloodRequestDto(
    int Id,
    string BloodType,
    int Units,
    string HospitalName,
    string Governorate,
    NeedUrgency Urgency,
    string? Note,
    double DistanceKm,
    bool AlreadyResponded,
    DateTime CreatedAt);

/// <summary>A donor who answered. The phone is shared because the donor chose to respond.</summary>
public record BloodResponderDto(
    int ResponseId,
    string DonorName,
    string? PhoneNumber,
    string BloodType,
    double DistanceKm,
    string? Message,
    DateTime CreatedAt);

/// <summary>Body of a donor's response.</summary>
public record RespondToBloodRequest(string? Message);

/// <summary>The requester closes the request: fulfilled or cancelled.</summary>
public record CloseBloodRequest(bool Fulfilled);
