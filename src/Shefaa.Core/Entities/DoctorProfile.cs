namespace Shefaa.Core.Entities;

/// <summary>ENT-004 DoctorProfile: professional profile of a volunteer doctor (FR-002, FR-004).</summary>
public class DoctorProfile : IEntity
{
    public int Id { get; set; }

    /// <summary>Doctor user (ApplicationUser.Id), unique.</summary>
    public string UserId { get; set; } = string.Empty;

    public string Specialty { get; set; } = string.Empty;

    /// <summary>Years of experience shown on the profile (unit TBD in ERD).</summary>
    public int? ExperienceYears { get; set; }

    /// <summary>Set by an admin after document verification (FR-004).</summary>
    public bool IsVerified { get; set; }
}
