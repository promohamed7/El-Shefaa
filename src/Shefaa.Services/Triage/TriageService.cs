using Microsoft.Extensions.Logging;
using Shefaa.Services.Consultations;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Triage;

/// <summary>Settings for the triage assistant (BE3-09), bound from the <c>Triage</c> configuration section.</summary>
public class TriageOptions
{
    /// <summary>Anthropic API key. When empty, the assistant runs on <see cref="TriageRules"/> only.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Claude model id.</summary>
    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>Most follow-up questions before the assistant must recommend.</summary>
    public int MaxFollowUps { get; set; } = 3;
}

/// <summary>What a language model proposes for one triage step. Null fields mean "no opinion".</summary>
public record TriageSuggestion(string? FollowUpQuestion, string? Specialty, TriageUrgency? Urgency, string? Advice);

/// <summary>
/// A model that proposes the next triage step. Implementations return null when they cannot answer (not configured,
/// refusal, unreadable reply); the service then falls back to <see cref="TriageRules"/>.
/// </summary>
public interface ITriageModel
{
    /// <summary>Proposes a follow-up question or a recommendation.</summary>
    /// <param name="request">Symptoms and answers so far.</param>
    /// <param name="mustRecommend">True when no more questions are allowed.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<TriageSuggestion?> SuggestAsync(TriageRequest request, bool mustRecommend, CancellationToken ct = default);
}

/// <summary>Used when no model is configured: always defers to the rules.</summary>
public sealed class NoTriageModel : ITriageModel
{
    /// <inheritdoc />
    public Task<TriageSuggestion?> SuggestAsync(TriageRequest request, bool mustRecommend, CancellationToken ct = default) =>
        Task.FromResult<TriageSuggestion?>(null);
}

/// <summary>Symptom checker that suggests a specialty before the patient asks a question or books a session (BE3-09).</summary>
public interface ITriageService
{
    /// <summary>
    /// Runs one triage step. Emergency warning signs stop it at once. Otherwise the model (or the rules) either asks a
    /// follow-up question or recommends a specialty and urgency. After <see cref="TriageOptions.MaxFollowUps"/>
    /// answers it always recommends.
    /// </summary>
    Task<TriageResult> AssessAsync(TriageRequest request, CancellationToken ct = default);
}

/// <inheritdoc cref="ITriageService" />
public class TriageService(ITriageModel model, TriageOptions options, ILogger<TriageService> logger) : ITriageService
{
    /// <summary>Source value when the model produced the step.</summary>
    public const string SourceAi = "ai";

    /// <summary>Source value when the keyword rules produced the step.</summary>
    public const string SourceRules = "rules";

    /// <inheritdoc />
    public async Task<TriageResult> AssessAsync(TriageRequest request, CancellationToken ct = default)
    {
        var answers = request.Answers ?? [];

        // Safety first and without any model: the same detector the consultation form uses.
        var signs = EmergencyDetector.Find(TriageRules.AllText(request));
        if (signs.Count > 0)
        {
            return new TriageResult(true, signs, null, null, TriageUrgency.Emergency, EmergencyDetector.EmergencyMessage,
                SourceRules, ConsultationService.DisclaimerText);
        }

        var mustRecommend = answers.Count >= options.MaxFollowUps;

        TriageSuggestion? suggestion = null;
        try
        {
            suggestion = await model.SuggestAsync(request, mustRecommend, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Triage model failed; using the keyword rules.");
        }

        var step = Accept(suggestion, mustRecommend);
        if (step is not null)
        {
            return step;
        }

        return TriageRules.Assess(request, mustRecommend) with { Disclaimer = ConsultationService.DisclaimerText };
    }

    /// <summary>Turns a model suggestion into a result, or returns null when it is unusable.</summary>
    private static TriageResult? Accept(TriageSuggestion? s, bool mustRecommend)
    {
        if (s is null)
        {
            return null;
        }

        var question = string.IsNullOrWhiteSpace(s.FollowUpQuestion) || mustRecommend ? null : s.FollowUpQuestion.Trim();
        if (question is not null)
        {
            return new TriageResult(false, [], question, null, null, string.Empty, SourceAi, ConsultationService.DisclaimerText);
        }

        var specialty = Shefaa.Core.Constants.Specialties.Normalize(s.Specialty);
        if (specialty is null)
        {
            return null;
        }

        // The model may say "emergency" without a keyword hit; trust it, the cost of a false alarm is a banner.
        var urgency = s.Urgency ?? TriageUrgency.Low;
        var emergency = urgency == TriageUrgency.Emergency;
        var advice = emergency ? EmergencyDetector.EmergencyMessage : (s.Advice ?? string.Empty).Trim();
        return new TriageResult(emergency, [], null, specialty, urgency, advice, SourceAi, ConsultationService.DisclaimerText);
    }
}
