using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>BloodRequest: someone needs blood units at a hospital; compatible donors in the radius are alerted (BE3-06).</summary>
public class BloodRequest : IEntity
{
    public int Id { get; set; }

    public string RequesterId { get; set; } = string.Empty;

    /// <summary>The patient's blood type (the recipient).</summary>
    public string BloodType { get; set; } = string.Empty;

    public int Units { get; set; }

    public string HospitalName { get; set; } = string.Empty;

    public string Governorate { get; set; } = string.Empty;

    /// <summary>The hospital's location, the centre of the alert radius.</summary>
    public double LocationLat { get; set; }

    public double LocationLng { get; set; }

    public int RadiusKm { get; set; }

    public NeedUrgency Urgency { get; set; }

    public string? Note { get; set; }

    public BloodRequestStatus Status { get; set; } = BloodRequestStatus.Open;

    /// <summary>How many donors were alerted when the request was posted.</summary>
    public int AlertedDonors { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public List<BloodResponse> Responses { get; set; } = [];
}
