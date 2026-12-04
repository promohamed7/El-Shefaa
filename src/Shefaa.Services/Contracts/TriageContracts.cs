namespace Shefaa.Services.Contracts;

/// <summary>One follow-up question the assistant asked and the patient's answer (BE3-09).</summary>
public record TriageTurn(string Question, string Answer);

/// <summary>
/// A triage step: the patient's symptoms and the follow-up answers given so far. The endpoint is stateless: the client
/// sends the whole conversation each time.
/// </summary>
public record TriageRequest(string Symptoms, int? Age, IReadOnlyList<TriageTurn>? Answers);

/// <summary>How soon the patient should see a doctor.</summary>
public enum TriageUrgency
{
    /// <summary>A free question to a doctor is enough.</summary>
    Low,

    /// <summary>See a doctor in the next days (book a session).</summary>
    Medium,

    /// <summary>See a doctor today.</summary>
    High,

    /// <summary>Call the ambulance now.</summary>
    Emergency,
}

/// <summary>
/// The assistant's reply: either a follow-up question (<see cref="FollowUpQuestion"/> set, no specialty yet) or a
/// recommendation (<see cref="Specialty"/> set). Emergencies stop the conversation at once.
/// </summary>
public record TriageResult(
    bool IsEmergency,
    IReadOnlyList<string> WarningSigns,
    string? FollowUpQuestion,
    string? Specialty,
    TriageUrgency? Urgency,
    string Advice,
    string Source,
    string Disclaimer);
