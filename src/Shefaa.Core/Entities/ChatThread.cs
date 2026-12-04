namespace Shefaa.Core.Entities;

/// <summary>
/// ENT-016 ChatThread: the conversation opened when a donation request is accepted (FR-025).
/// It belongs to exactly one of a donation request or a consultation (FR-033).
/// </summary>
public class ChatThread : IEntity
{
    public int Id { get; set; }

    public int? DonationRequestId { get; set; }

    public DonationRequest? DonationRequest { get; set; }

    /// <summary>Consultation session (BE3). No foreign key until BE3 adds the Consultation table.</summary>
    public int? ConsultationId { get; set; }

    public DateTime CreatedAt { get; set; }
}