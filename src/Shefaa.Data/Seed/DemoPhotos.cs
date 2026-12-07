using System.Globalization;
using System.Net;
using Shefaa.Core.Entities;

namespace Shefaa.Data.Seed;

/// <summary>
/// Draws the two photos a medicine listing needs (the pack and its expiry label) as small SVG illustrations, so the
/// demo listings pass the two-photo rule and show the listing's own name, strength and expiry date.
/// </summary>
internal static class DemoPhotos
{
    private const string Font = "'Helvetica Neue', Arial, sans-serif";

    // One band colour per category, from the Wasla palette and a few quiet companions.
    private static readonly Dictionary<string, string> Bands = new()
    {
        ["Pain and Fever"] = "#C9553D",
        ["Cold and Allergy"] = "#3F7CAC",
        ["Digestive"] = "#6B8F3A",
        ["Vitamins and Supplements"] = "#D9A21B",
        ["Antibiotics"] = "#7A4E8C",
        ["Diabetes"] = "#2E7D74",
        ["Blood Pressure and Heart"] = "#B23A48",
    };

    /// <summary>The front of the box: brand name, strength, form and a category band.</summary>
    public static string Pack(Medicine medicine, int seed)
    {
        var band = Bands.GetValueOrDefault(medicine.Category?.Name ?? "", "#5F6457");
        var name = Escape(medicine.BrandName);
        var strength = Escape(string.Join(" / ", medicine.Ingredients.Select(i => i.Strength)));
        var ingredients = Escape(string.Join(" + ", medicine.Ingredients.Select(i => i.ActiveIngredient?.Name ?? "")));
        var form = medicine.IsColdChain ? "Solution for injection · 1 pen" : $"{(seed % 2 == 0 ? 20 : 30)} film-coated tablets";
        var tilt = (seed % 7) - 3; // -3..3 degrees, so the photos do not all look the same
        var nameSize = name.Length > 10 ? 44 : 54;

        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 600" width="800" height="600">
              <defs>
                <linearGradient id="bg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ECE9E1"/><stop offset="1" stop-color="#D6D3C8"/></linearGradient>
                <linearGradient id="side" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#E4E1D8"/><stop offset="1" stop-color="#CFCBBF"/></linearGradient>
                <filter id="soft" x="-20%" y="-20%" width="140%" height="160%"><feGaussianBlur stdDeviation="14"/></filter>
              </defs>
              <rect width="800" height="600" fill="url(#bg)"/>
              <ellipse cx="412" cy="505" rx="330" ry="40" fill="#9C998D" opacity="0.45" filter="url(#soft)"/>
              <g transform="translate(400 300) scale(1.28) translate(-400 -300) rotate({tilt} 400 300)">
                <polygon points="150,150 600,150 650,118 200,118" fill="#F7F5F0"/>
                <polygon points="600,150 650,118 650,428 600,460" fill="url(#side)"/>
                <rect x="150" y="150" width="450" height="310" fill="#FBFAF7"/>
                <rect x="150" y="150" width="450" height="14" fill="{band}"/>
                <rect x="150" y="380" width="450" height="80" fill="{band}"/>
                <polygon points="600,150 650,118 650,132 600,164" fill="{band}" opacity="0.8"/>
                <polygon points="600,380 650,348 650,428 600,460" fill="{band}" opacity="0.8"/>
                <text x="182" y="248" font-family="{Font}" font-size="{nameSize}" font-weight="700" fill="#272B26">{name}</text>
                <text x="184" y="292" font-family="{Font}" font-size="26" font-weight="600" fill="{band}">{strength}</text>
                <text x="184" y="330" font-family="{Font}" font-size="17" fill="#5F6457">{ingredients}</text>
                <text x="184" y="428" font-family="{Font}" font-size="19" font-weight="600" fill="#FBFAF7">{Escape(form)}</text>
                <circle cx="552" cy="215" r="24" fill="none" stroke="{band}" stroke-width="5"/>
                <circle cx="552" cy="215" r="8" fill="{band}"/>
              </g>
            </svg>
            """;
    }

    /// <summary>A close-up of the printed batch, manufacture and expiry dates on the box flap.</summary>
    public static string ExpiryLabel(DateOnly expiry, int seed)
    {
        var made = expiry.AddMonths(-24);
        var lot = $"{24 + seed % 3}K{10 + seed % 89:D2}";
        var tilt = (seed % 5) - 2;
        string Line(string label, string value, int y) =>
            $"""<text x="215" y="{y}" font-family="'Courier New', monospace" font-size="40" font-weight="700" fill="#2B2D2A" letter-spacing="4">{label}</text><text x="380" y="{y}" font-family="'Courier New', monospace" font-size="40" font-weight="700" fill="#2B2D2A" letter-spacing="4">{value}</text>""";

        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 600" width="800" height="600">
              <defs>
                <linearGradient id="card" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#F3EFE4"/><stop offset="1" stop-color="#E2DCCB"/></linearGradient>
                <pattern id="grain" width="6" height="6" patternUnits="userSpaceOnUse"><circle cx="1" cy="1" r="0.8" fill="#CFC8B5" opacity="0.6"/><circle cx="4" cy="4" r="0.6" fill="#D8D2C0" opacity="0.6"/></pattern>
              </defs>
              <rect width="800" height="600" fill="#C9C5B8"/>
              <g transform="rotate({tilt} 400 300)">
                <rect x="90" y="110" width="620" height="380" rx="6" fill="url(#card)"/>
                <rect x="90" y="110" width="620" height="380" rx="6" fill="url(#grain)"/>
                <line x1="90" y1="165" x2="710" y2="165" stroke="#D3CCB8" stroke-width="3"/>
                <rect x="180" y="205" width="440" height="230" rx="4" fill="none" stroke="#B9B19B" stroke-width="2" stroke-dasharray="6 6"/>
                {Line("LOT", lot, 270)}
                {Line("MFG", made.ToString("MM/yyyy", CultureInfo.InvariantCulture), 335)}
                {Line("EXP", expiry.ToString("MM/yyyy", CultureInfo.InvariantCulture), 400)}
              </g>
            </svg>
            """;
    }

    private static string Escape(string text) => WebUtility.HtmlEncode(text);
}
