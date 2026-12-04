using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Logging;
using Shefaa.Core.Constants;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Triage;

/// <summary>
/// Triage step proposed by Claude through the official Anthropic SDK (BE3-09). The reply is a small JSON object;
/// anything unreadable, a refusal or a specialty outside <see cref="Specialties.All"/> makes it return null, and
/// <see cref="TriageService"/> falls back to the keyword rules.
/// </summary>
public sealed class ClaudeTriageModel(AnthropicClient client, TriageOptions options, ILogger<ClaudeTriageModel> logger) : ITriageModel
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly string SystemPrompt =
        "You are the triage assistant of Shefaa, an Egyptian medical donation and consultation platform. "
        + "You never diagnose or prescribe. You only decide which medical specialty the patient should ask, and how soon.\n"
        + "Allowed specialties (use the exact name): " + string.Join(", ", Specialties.All) + ".\n"
        + "Reply with ONLY one JSON object, no markdown, with these fields:\n"
        + "{\"followUpQuestion\": string or null, \"specialty\": string or null, \"urgency\": \"Low\"|\"Medium\"|\"High\"|\"Emergency\" or null, \"advice\": string or null}\n"
        + "Either ask ONE short follow-up question (specialty null) when the answer would change the specialty or urgency, "
        + "or recommend (followUpQuestion null, specialty and urgency set, advice of one or two sentences). "
        + "Low = a free written question is enough; Medium = book a session in the next days; High = see a doctor today; "
        + "Emergency = call the ambulance (123) now. "
        + "Write the question and advice in the patient's language (Egyptian Arabic or English).";

    /// <inheritdoc />
    public async Task<TriageSuggestion?> SuggestAsync(TriageRequest request, bool mustRecommend, CancellationToken ct = default)
    {
        var response = await client.Messages.Create(new MessageCreateParams
        {
            Model = options.Model,
            MaxTokens = 4000,
            OutputConfig = new OutputConfig { Effort = Effort.Low },
            System = SystemPrompt,
            Messages = [new UserMessageParam { Content = BuildPrompt(request, mustRecommend) }],
        }, ct);

        if (response.StopReason == StopReason.Refusal)
        {
            logger.LogInformation("Triage model declined the request; using the keyword rules.");
            return null;
        }

        var text = string.Concat(response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));
        return Parse(text);
    }

    /// <summary>Reads the JSON object from the reply, tolerating text around it. Returns null when it is not readable.</summary>
    public static TriageSuggestion? Parse(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<TriageSuggestion>(text[start..(end + 1)], Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string BuildPrompt(TriageRequest request, bool mustRecommend)
    {
        var sb = new StringBuilder();
        sb.Append("Symptoms: ").AppendLine(request.Symptoms);
        if (request.Age is not null)
        {
            sb.Append("Age: ").Append(request.Age).AppendLine();
        }

        foreach (var turn in request.Answers ?? [])
        {
            sb.Append("Q: ").AppendLine(turn.Question).Append("A: ").AppendLine(turn.Answer);
        }

        if (mustRecommend)
        {
            sb.AppendLine("No more questions are allowed: recommend now.");
        }

        return sb.ToString();
    }
}
