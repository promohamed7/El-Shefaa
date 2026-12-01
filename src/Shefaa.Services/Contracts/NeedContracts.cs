using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Medicine needed (BE2-13) ----

/// <summary>A new "Medicine Needed" request. Lat and lng go together; radius needs them (default 25 km).</summary>
public record CreateNeedRequest(
    int MedicineId,
    NeedUrgency Urgency,
    string Governorate,
    double? Lat,
    double? Lng,
    int? RadiusKm);

/// <summary>A need as its owner sees it.</summary>
public record NeedDto(
    int Id,
    int MedicineId,
    string MedicineName,
    NeedUrgency Urgency,
    string Governorate,
    double? Lat,
    double? Lng,
    int? RadiusKm,
    NeedStatus Status,
    DateTime CreatedAt);

/// <summary>A need on the donors' board: no seeker identity and no exact location.</summary>
public record PublicNeedDto(
    int Id,
    int MedicineId,
    string MedicineName,
    NeedUrgency Urgency,
    string Governorate,
    DateTime CreatedAt);

/// <summary>An active need that matches a new listing. For BE3 notifications; not exposed by the API.</summary>
public record NeedMatchDto(int NeedId, string SeekerId, NeedUrgency Urgency);