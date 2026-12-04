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

    /// <summary>Consultation session (BE3-05). The thread opens when the session is booked.</summary>
    public int? ConsultationId { get; set; }

    public Consultation? Consultation { get; set; }

    public DateTime CreatedAt { get; set; }
}