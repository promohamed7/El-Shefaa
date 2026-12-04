using System.Text;

namespace Shefaa.Services.Consultations;

/// <summary>
/// Finds emergency warning signs in free text, in English and Arabic (BE3-01). When it finds one, the patient is told
/// to call an ambulance instead of waiting for an online answer. The list is deliberately broad: a false alarm costs
/// one banner, a missed emergency can cost a life.
/// </summary>
public static class EmergencyDetector
{
    /// <summary>Egypt's ambulance number.</summary>
    public const string AmbulanceNumber = "123";

    /// <summary>Message shown with an emergency warning.</summary>
    public const string EmergencyMessage =
        "Your description may indicate a medical emergency. Do not wait for an online answer: call the ambulance on "
        + AmbulanceNumber + " or go to the nearest emergency department now. "
        + "قد تشير الأعراض إلى حالة طارئة. لا تنتظر الرد، اتصل بالإسعاف على " + AmbulanceNumber + " أو توجه لأقرب طوارئ فوراً.";

    private static readonly string[] Keywords =
    [
        // English
        "chest pain", "heart attack", "can't breathe", "cannot breathe", "can not breathe", "difficulty breathing",
        "shortness of breath", "choking", "unconscious", "fainted", "passed out", "not breathing", "stroke",
        "face drooping", "slurred speech", "seizure", "convulsion", "severe bleeding", "heavy bleeding",
        "bleeding heavily", "vomiting blood", "coughing blood", "suicide", "kill myself", "overdose", "poisoning",
        "poisoned", "severe burn", "anaphylaxis", "allergic reaction swelling", "throat swelling", "head injury",
        "stiff neck and fever", "baby not breathing",

        // Arabic (written after normalisation: no diacritics, ا for أ/إ/آ, ه for ة, ي for ى)
        "الم في الصدر", "الم بالصدر", "وجع في الصدر", "ذبحه صدريه", "ازمه قلبيه", "جلطه", "سكته دماغيه",
        "ضيق تنفس", "ضيق في التنفس", "مش قادر اتنفس", "مش قادره اتنفس", "صعوبه في التنفس", "اختناق",
        "فقدان الوعي", "فقد الوعي", "اغماء", "اغمي عليه", "تشنج", "تشنجات", "نزيف شديد", "نزيف حاد",
        "ترجيع دم", "قيء دم", "كحه بدم", "انتحار", "اموت نفسي", "جرعه زايده", "جرعه زائده", "تسمم",
        "حرق شديد", "حروق شديده", "تورم الحلق", "ورم في الزور", "اصابه في الراس", "شلل مفاجئ",
    ];

    private static readonly string[] NormalizedKeywords = Keywords.Select(Normalize).ToArray();

    /// <summary>The warning signs found in <paramref name="text"/>, or an empty list.</summary>
    public static IReadOnlyList<string> Find(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var normalized = Normalize(text);
        var found = new List<string>();
        for (var i = 0; i < NormalizedKeywords.Length; i++)
        {
            if (normalized.Contains(NormalizedKeywords[i], StringComparison.Ordinal))
            {
                found.Add(Keywords[i]);
            }
        }

        return found;
    }

    /// <summary>True when any of the texts contains a warning sign.</summary>
    public static bool IsEmergency(params string?[] texts) => texts.Any(t => Find(t).Count > 0);

    /// <summary>
    /// Lower-cases, removes Arabic diacritics and tatweel, unifies alef, taa marbuta and alef maqsura, and collapses
    /// whitespace, so "ألمٌ  في الصدر" and "الم في الصدر" compare equal.
    /// </summary>
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        var lastWasSpace = false;

        foreach (var raw in text.ToLowerInvariant())
        {
            var c = raw switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                '’' => '\'',
                _ => raw,
            };

            // Arabic diacritics (U+064B to U+0652) and tatweel (U+0640).
            if (c is >= 'ً' and <= 'ْ' or 'ـ')
            {
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace)
                {
                    sb.Append(' ');
                }

                lastWasSpace = true;
                continue;
            }

            sb.Append(c);
            lastWasSpace = false;
        }

        return sb.ToString().Trim();
    }
}
