namespace Shefaa.Services.Listings;

/// <summary>Rules for listing photos: allowed types and size (FR-009).</summary>
public static class ImageRules
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public const int MaxImagesPerListing = 5;

    private static readonly Dictionary<string, string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
    };

    public static string ExtensionFor(string contentType) => Extensions[contentType];

    /// <summary>Returns an error message, or null when the file is acceptable.</summary>
    public static string? Validate(string contentType, long length)
    {
        if (!Extensions.ContainsKey(contentType)) return "Only JPEG, PNG or WebP images are accepted.";
        if (length <= 0) return "The file is empty.";
        if (length > MaxBytes) return "The image must be 5 MB or smaller.";
        return null;
    }
}