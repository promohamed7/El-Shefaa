namespace Shefaa.Core.Entities;

/// <summary>
/// ENT-021 Review: a rating of a user. Context links (DonationListingId, ConsultationId) are added
/// by BE2/BE3 once those entities exist.
/// </summary>
public class Review : IEntity
{
    public int Id { get; set; }

    public string ReviewerId { get; set; } = string.Empty;

    public string RevieweeId { get; set; } = string.Empty;

    /// <summary>1–5 (scale proposed in the SQLite prototype).</summary>
    public int Rating { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The consultation this rating is about, when a patient rates a doctor (BE3-03). One rating per consultation.</summary>
    public int? ConsultationId { get; set; }
}
