using Shefaa.Core.Constants;
using Shefaa.Services.Consultations;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Triage;

/// <summary>
/// Keyword-based triage (BE3-09): the fallback when no language model is configured or it fails. Matches symptoms in
/// English and Arabic (normalised with <see cref="EmergencyDetector.Normalize"/>) to a specialty. When nothing
/// matches it asks one general question, then recommends General Practice.
/// </summary>
public static class TriageRules
{
    /// <summary>Asked when the first description matches no specialty.</summary>
    public const string GeneralQuestion =
        "Where in your body is the problem, and since when? / فين مكان المشكلة في جسمك ومن امتى؟";

    // Order matters: the first specialty with the most hits wins, so more specific ones come first.
    private static readonly (string Specialty, string[] Keywords)[] Map =
    [
        (Specialties.Pediatrics, ["my baby", "my child", "my son", "my daughter", "infant", "toddler", "طفلي", "ابني", "بنتي", "رضيع"]),
        (Specialties.Dentistry, ["tooth", "teeth", "gum", "dental", "سنان", "ضرس", "لثه"]),
        (Specialties.Ophthalmology, ["eye", "vision", "blurred", "عين", "عيني", "نظر", "زغلله"]),
        (Specialties.Ent, ["ear", "throat", "sinus", "tonsil", "nose", "hearing", "ودن", "اذن", "زور", "حلق", "جيوب", "لوز", "مناخير"]),
        (Specialties.Dermatology, ["skin", "rash", "itch", "acne", "eczema", "hair loss", "جلد", "طفح", "حكه", "هرش", "حبوب", "اكزيما", "تساقط الشعر"]),
        (Specialties.Gynecology, ["period", "pregnan", "menstrua", "vaginal", "الدوره الشهريه", "حامل", "مهبل"]),
        (Specialties.Urology, ["urine", "urinat", "kidney stone", "prostate", "بول", "التبول", "حصوه", "بروستاتا"]),
        (Specialties.Cardiology, ["palpitation", "heart", "blood pressure", "hypertension", "خفقان", "قلب", "ضغط"]),
        (Specialties.Pulmonology, ["cough", "asthma", "wheez", "phlegm", "كحه", "ربو", "صفير", "بلغم"]),
        (Specialties.Gastroenterology, ["stomach", "abdominal", "diarrh", "constipat", "vomit", "nausea", "heartburn", "بطن", "معده", "اسهال", "امساك", "ترجيع", "غثيان", "حموضه"]),
        (Specialties.Endocrinology, ["diabet", "thyroid", "sugar level", "سكر", "غده", "درقيه"]),
        (Specialties.Neurology, ["headache", "migraine", "numb", "dizz", "tremor", "صداع", "صداع نصفي", "تنميل", "دوخه", "رعشه"]),
        (Specialties.Orthopedics, ["back pain", "joint", "knee", "fracture", "sprain", "shoulder", "ضهر", "ظهر", "مفصل", "ركبه", "كسر", "التواء", "كتف"]),
        (Specialties.Psychiatry, ["anxiety", "depress", "panic", "insomnia", "can't sleep", "قلق", "اكتئاب", "توتر", "نوم", "ارق"]),
    ];

    private static readonly (string Specialty, string[] Keywords)[] NormalizedMap =
        Map.Select(m => (m.Specialty, m.Keywords.Select(EmergencyDetector.Normalize).ToArray())).ToArray();

    /// <summary>The symptoms and every answer, as one text to scan.</summary>
    public static string AllText(TriageRequest request) =>
        string.Join(' ', new[] { request.Symptoms }.Concat((request.Answers ?? []).Select(a => a.Answer)));

    /// <summary>The best matching specialty for <paramref name="text"/>, or null when nothing matches.</summary>
    public static string? MatchSpecialty(string text)
    {
        var normalized = EmergencyDetector.Normalize(text);
        var words = " " + new string(normalized.Select(c => char.IsLetterOrDigit(c) || c == '\'' ? c : ' ').ToArray());
        var best = NormalizedMap
            .Select(m => (m.Specialty, Hits: m.Item2.Count(k => Contains(normalized, words, k))))
            .Where(x => x.Hits > 0)
            .OrderByDescending(x => x.Hits)
            .FirstOrDefault();
        return best.Specialty;
    }

    /// <summary>
    /// English keywords must start a word ("ear" must not match "heart"); Arabic ones may follow a prefix such as
    /// "ال" or "و", so they match anywhere.
    /// </summary>
    private static bool Contains(string normalized, string words, string keyword) =>
        keyword.All(char.IsAscii)
            ? words.Contains(" " + keyword, StringComparison.Ordinal)
            : normalized.Contains(keyword, StringComparison.Ordinal);

    /// <summary>One rule-based step. The caller adds the disclaimer.</summary>
    public static TriageResult Assess(TriageRequest request, bool mustRecommend)
    {
        var specialty = MatchSpecialty(AllText(request));
        if (specialty is null && !mustRecommend && (request.Answers ?? []).Count == 0)
        {
            return new TriageResult(false, [], GeneralQuestion, null, null, string.Empty, TriageService.SourceRules, string.Empty);
        }

        specialty ??= Specialties.GeneralPractice;
        var urgency = specialty == Specialties.Pediatrics || request.Age is < 2 or >= 70 ? TriageUrgency.Medium : TriageUrgency.Low;
        var advice = urgency == TriageUrgency.Medium
            ? $"We suggest booking a session with {specialty} in the next days."
            : $"We suggest asking a free question to {specialty}.";
        return new TriageResult(false, [], null, specialty, urgency, advice, TriageService.SourceRules, string.Empty);
    }
}
