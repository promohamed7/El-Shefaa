using Microsoft.AspNetCore.Identity;
using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>
/// ENT-001 ApplicationUser: registered account extending the ASP.NET Identity user.
/// One account can act as donor, seeker, patient, blood requester and blood donor.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Display name (ERD: TBD, kept optional).</summary>
    public string? FullName { get; set; }

    /// <summary>Calculated trust score, 0–100 (FR-005, BE1-13).</summary>
    public decimal TrustScore { get; set; }

    /// <summary>Account standing (FR-047, D-05).</summary>
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;

    /// <summary>Registration time (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
