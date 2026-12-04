namespace Shefaa.Core.Entities;

/// <summary>BloodDonor: a user who volunteers to donate blood when someone nearby needs it (BE3-06). One per user.</summary>
public class BloodDonor : IEntity
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    /// <summary>One of <c>BloodGroups.All</c>.</summary>
    public string BloodType { get; set; } = string.Empty;

    public string Governorate { get; set; } = string.Empty;

    /// <summary>Where the donor usually is. Used for radius matching only, never shown to others.</summary>
    public double LocationLat { get; set; }

    public double LocationLng { get; set; }

    /// <summary>The donor can pause alerts without deleting the registration.</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>Last whole-blood donation; donors are not alerted again until the waiting period has passed.</summary>
    public DateOnly? LastDonationDate { get; set; }

    public DateTime CreatedAt { get; set; }
}
