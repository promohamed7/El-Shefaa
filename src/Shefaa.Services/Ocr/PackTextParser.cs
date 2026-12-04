using System.Text.RegularExpressions;

namespace Shefaa.Services.Ocr;

/// <summary>A catalog medicine as the parser sees it.</summary>
public record CatalogEntry(int Id, string BrandName, IReadOnlyList<(string Ingredient, string Strength)> Ingredients);

/// <summary>The result of reading the text of a pack.</summary>
public record ParsedPack(
    int? MedicineId,
    string? MedicineName,
    string? MatchedBy,
    IReadOnlyList<string> Strengths,
    DateOnly? ExpiryDate,
    IReadOnlyList<CatalogEntry> Candidates);

/// <summary>
/// Turns the raw text of a medicine pack into a catalog match, strengths and an expiry date (BE2-14).
/// Plain code, no AI: it only compares text with the catalog and looks for patterns.
/// </summary>
public static class PackTextParser
{
    private static readonly Regex NonAlnum = new(@"[^\p{L}\p{N}]+", RegexOptions.Compiled);

    private static readonly Regex StrengthRx = new(
        @"(?<![\d.,])(\d{1,5}(?:[.,]\d{1,2})?)\s?(mg|mcg|µg|μg|g|ml|iu|%)(?![a-z])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ExpiryLabelRx = new(
        @"\b(?:exp(?:iry)?(?:\s*date)?|use\s+before|best\s+before)\b\.?\s*[:\-]?\s*(?<tail>[^\r\n]{0,24})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] Months = ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];

    // Tried in this order. Each match is blanked out so a shorter rule cannot read part of it again.
    private static readonly (Regex Rx, Func<Match, DateOnly?> Build)[] DateRules =
    [
        // 31/12/2027 (day first)
        (new Regex(@"\b(?<d>\d{1,2})[/\-.](?<m>\d{1,2})[/\-.](?<y>\d{4})\b", RegexOptions.Compiled),
            m => Make(Int(m, "y"), Int(m, "m"), Int(m, "d"))),
        // 2027-12 or 2027-12-31
        (new Regex(@"\b(?<y>\d{4})[/\-.](?<m>\d{1,2})(?:[/\-.](?<d>\d{1,2}))?\b", RegexOptions.Compiled),
            m => m.Groups["d"].Success
                ? Make(Int(m, "y"), Int(m, "m"), Int(m, "d"))
                : EndOfMonth(Int(m, "y"), Int(m, "m"))),
        // 12/2027
        (new Regex(@"\b(?<m>\d{1,2})[/\-.](?<y>\d{4})\b", RegexOptions.Compiled),
            m => EndOfMonth(Int(m, "y"), Int(m, "m"))),
        // DEC 2027, Dec-27
        (new Regex(@"\b(?<mon>jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[a-z]*\.?[\s/\-.]*(?<y>\d{4}|\d{2})\b",
                RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => EndOfMonth(Year(Int(m, "y")), Array.IndexOf(Months, m.Groups["mon"].Value.ToLowerInvariant()) + 1)),
        // 12/27
        (new Regex(@"\b(?<m>\d{1,2})[/\-.](?<y>\d{2})\b", RegexOptions.Compiled),
            m => EndOfMonth(Year(Int(m, "y")), Int(m, "m"))),
    ];

    /// <summary>Reads the pack text against the catalog.</summary>
    public static ParsedPack Parse(string text, IReadOnlyList<CatalogEntry> catalog)
    {
        var words = " " + Normalize(text) + " ";
        var strengths = ExtractStrengths(text);
        var keys = strengths.Select(StrengthKey).ToList();

        var brandHits = catalog.Where(c => words.Contains(" " + Normalize(c.BrandName) + " ")).ToList();
        var ingredientHits = catalog
            .Where(c => c.Ingredients.Count > 0 && c.Ingredients.All(i => words.Contains(" " + Normalize(i.Ingredient) + " ")))
            .ToList();

        List<CatalogEntry> pool;
        string? matchedBy;
        if (brandHits.Count > 0)
        {
            pool = brandHits;
            matchedBy = "BrandName";
        }
        else
        {
            pool = ingredientHits;
            matchedBy = "Ingredient";
        }

        int Score(CatalogEntry c) => c.Ingredients.Count(i => keys.Any(k => StrengthMatches(i.Strength, k)));

        var ranked = pool.OrderByDescending(Score).ThenBy(c => c.BrandName).ToList();

        // When some medicines fit the strengths on the pack, the ones that do not are not worth suggesting.
        if (ranked.Count > 0 && Score(ranked[0]) > 0)
        {
            ranked = ranked.Where(c => Score(c) > 0).ToList();
        }

        // A clear winner: the only hit, or one that fits the strengths on the pack better than the rest.
        CatalogEntry? best = null;
        if (ranked.Count == 1) best = ranked[0];
        else if (ranked.Count > 1 && Score(ranked[0]) > Score(ranked[1])) best = ranked[0];

        return new ParsedPack(
            best?.Id,
            best?.BrandName,
            best is null ? null : matchedBy,
            strengths,
            ExtractExpiry(text),
            ranked.Take(5).ToList());
    }

    /// <summary>Strengths such as "500 mg" or "0.5 mg", in one format.</summary>
    public static IReadOnlyList<string> ExtractStrengths(string text)
        => StrengthRx.Matches(text)
            .Select(m =>
            {
                var value = m.Groups[1].Value.Replace(',', '.');
                var unit = m.Groups[2].Value.ToLowerInvariant();
                if (unit is "µg" or "μg") unit = "mcg";
                return $"{value} {unit}";
            })
            .Distinct()
            .Take(5)
            .ToList();

    /// <summary>The date after an EXP label, otherwise the latest date on the pack (a manufacture date is always earlier).</summary>
    public static DateOnly? ExtractExpiry(string text)
    {
        foreach (Match label in ExpiryLabelRx.Matches(text))
        {
            var dates = FindDates(label.Groups["tail"].Value);
            if (dates.Count > 0) return dates[0];
        }

        var all = FindDates(text);
        return all.Count > 0 ? all.Max() : null;
    }

    private static List<DateOnly> FindDates(string text)
    {
        var found = new List<DateOnly>();
        var work = text;

        foreach (var (rx, build) in DateRules)
        {
            foreach (Match m in rx.Matches(work))
            {
                if (build(m) is { } date) found.Add(date);
            }

            work = rx.Replace(work, m => new string(' ', m.Length));
        }

        return found;
    }

    private static string Normalize(string s) => NonAlnum.Replace(s.ToLowerInvariant(), " ").Trim();

    private static string StrengthKey(string s) => s.Replace(" ", string.Empty).ToLowerInvariant();

    // "100 IU" on the pack matches the catalog's "100 IU/ml".
    private static bool StrengthMatches(string catalogStrength, string key)
    {
        var c = StrengthKey(catalogStrength);
        return c == key || c.StartsWith(key + "/", StringComparison.Ordinal);
    }

    private static int Int(Match m, string group) => int.Parse(m.Groups[group].Value);

    private static int Year(int y) => y < 100 ? 2000 + y : y;

    private static DateOnly? Make(int year, int month, int day)
        => year is >= 2000 and <= 2100 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

    private static DateOnly? EndOfMonth(int year, int month)
        => year is >= 2000 and <= 2100 && month is >= 1 and <= 12
            ? new DateOnly(year, month, DateTime.DaysInMonth(year, month))
            : null;
}