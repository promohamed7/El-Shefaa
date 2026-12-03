namespace Shefaa.Core.Enums;

/// <summary>What kind of consultation this is (BE3-01, BE3-04).</summary>
public enum ConsultationKind
{
    /// <summary>A written question that any doctor of the specialty can answer.</summary>
    Question,

    /// <summary>A booked session with one doctor in an availability slot.</summary>
    Session
}

/// <summary>Consultation state (D-05). Questions use Open, Answered, Closed; sessions use Booked, Completed, Cancelled.</summary>
public enum ConsultationStatus
{
    Open,
    Answered,
    Closed,
    Booked,
    Completed,
    Cancelled
}
