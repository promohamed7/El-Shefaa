using System.Text.RegularExpressions;

namespace Shefaa.Services.Common;

/// <summary>
/// Removes markup from free-text input (BE1-08, XSS). The React client also escapes output,
/// so this is a second layer and not the only defence.
/// </summary>
public static partial class InputSanitizer
{
    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagPattern();

    /// <summary>Strips HTML tags and trims. Returns null for null input.</summary>
    public static string? Clean(string? input)
    {
        if (input is null)
        {
            return null;
        }

        return TagPattern().Replace(input, string.Empty).Trim();
    }
}
