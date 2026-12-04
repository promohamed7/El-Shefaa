namespace Shefaa.Core.Entities;

/// <summary>ConsultationAnswer: a verified doctor's answer to a question (BE3-03). The first answer assigns the doctor.</summary>
public class ConsultationAnswer : IEntity
{
    public int Id { get; set; }

    public int ConsultationId { get; set; }

    public Consultation? Consultation { get; set; }

    /// <summary>Answering doctor (ApplicationUser.Id).</summary>
    public string DoctorId { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
