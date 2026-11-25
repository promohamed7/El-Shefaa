using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>ENT-005 PartnerProfile: partner pharmacy, charity or clinic (FR-002, FR-004).</summary>
public class PartnerProfile : IEntity
{
    public int Id { get; set; }

    /// <summary>Partner user (ApplicationUser.Id), unique.</summary>
    public string UserId { get; set; } = string.Empty;

    public PartnerType PartnerType { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Latitude of the partner's location; coordinates are stored as plain values until BE2 decides the spatial type.</summary>
    public double? LocationLat { get; set; }

    /// <summary>Longitude of the partner's location.</summary>
    public double? LocationLng { get; set; }

    /// <summary>Set by an admin after document verification (FR-004).</summary>
    public bool IsVerified { get; set; }
}
