namespace Shefaa.Core.Entities;

/// <summary>BloodResponse: a donor answers a blood request and agrees to share their phone with the requester (BE3-06).</summary>
public class BloodResponse : IEntity
{
    public int Id { get; set; }

    public int BloodRequestId { get; set; }

    public BloodRequest? BloodRequest { get; set; }

    /// <summary>Responding donor (ApplicationUser.Id).</summary>
    public string DonorUserId { get; set; } = string.Empty;

    public string? Message { get; set; }

    public DateTime CreatedAt { get; set; }
}
