namespace Shefaa.Core.Entities;

/// <summary>ENT-002 HealthProfile: basic, private health profile of a user (FR-007). One per user.</summary>
public class HealthProfile : IEntity
{
    public int Id { get; set; }

    /// <summary>Owner (ApplicationUser.Id).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>One of A+, A-, B+, B-, AB+, AB-, O+, O-; null when unknown.</summary>
    public string? BloodType { get; set; }

    public string? ChronicConditions { get; set; }

    public string? CurrentMedications { get; set; }

    /// <summary>Private by default (FR-007).</summary>
    public bool IsPrivate { get; set; } = true;
}
