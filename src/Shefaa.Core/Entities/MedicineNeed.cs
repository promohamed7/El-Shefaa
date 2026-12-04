using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>ENT-013 MedicineNeed: a "Medicine Needed" request with urgency (FR-022, FR-052).</summary>
public class MedicineNeed : IEntity
{
    public int Id { get; set; }

    /// <summary>Requesting user (ApplicationUser.Id).</summary>
    public string SeekerId { get; set; } = string.Empty;

    public int MedicineId { get; set; }

    public Medicine? Medicine { get; set; }

    public NeedUrgency Urgency { get; set; }

    /// <summary>Search centre. Both coordinates are set, or neither (source TBD in the ERD).</summary>
    public double? LocationLat { get; set; }

    public double? LocationLng { get; set; }

    /// <summary>Alert radius in km. Only with a location (TBD in the ERD).</summary>
    public int? RadiusKm { get; set; }

    /// <summary>Used for the shortage heatmap (FR-052).</summary>
    public string Governorate { get; set; } = string.Empty;

    public NeedStatus Status { get; set; } = NeedStatus.Active;

    public DateTime CreatedAt { get; set; }
}