using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>
/// Consultation: a free medical question from a patient, or a booked session with a doctor (BE3-01).
/// The patient can ask for a dependent and can hide their name from doctors.
/// </summary>
public class Consultation : IEntity
{
    public int Id { get; set; }

    /// <summary>Patient who asked (ApplicationUser.Id).</summary>
    public string PatientId { get; set; } = string.Empty;

    /// <summary>Set when the patient asks for one of their dependents.</summary>
    public int? DependentId { get; set; }

    public ConsultationKind Kind { get; set; } = ConsultationKind.Question;

    /// <summary>One of <c>Specialties.All</c>. Routes the question to the doctor queue.</summary>
    public string Specialty { get; set; } = string.Empty;

    /// <summary>Short summary of the problem shown in the doctor queue.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Symptoms and details in the patient's words.</summary>
    public string Symptoms { get; set; } = string.Empty;

    /// <summary>When true, doctors see "Anonymous" instead of the patient's name.</summary>
    public bool IsAnonymous { get; set; }

    /// <summary>The text contained emergency keywords, so the patient was told to call an ambulance.</summary>
    public bool IsEmergency { get; set; }

    public ConsultationStatus Status { get; set; } = ConsultationStatus.Open;

    /// <summary>
    /// The doctor in charge (ApplicationUser.Id): the first doctor who answered a question, or the doctor of a
    /// booked session. Null while a question waits in the queue (BE3-03).
    /// </summary>
    public string? DoctorId { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>The booked slot of a session while it holds the slot; cleared when the session is cancelled (BE3-04).</summary>
    public int? SlotId { get; set; }

    /// <summary>Start time (UTC) of a session, kept after cancellation for the history (BE3-04).</summary>
    public DateTime? ScheduledAt { get; set; }

    /// <summary>When the question was closed, or the session completed or cancelled.</summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>The patient lets the doctor in charge read their health profile for this consultation only (BE3-05).</summary>
    public bool ShareHealthProfile { get; set; }

    /// <summary>The doctor's summary written when a session is completed (BE3-05).</summary>
    public string? Summary { get; set; }

    public List<ConsultationAttachment> Attachments { get; set; } = [];

    public List<ConsultationAnswer> Answers { get; set; } = [];
}
