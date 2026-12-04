using Shefaa.Services.Storage;

namespace Shefaa.Services.Listings;

/// <summary>Image upload rules for listing photos, prescriptions and OCR (JPEG, PNG or WebP, up to 5 MB).</summary>
public static class ImageRules
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public const int MaxImagesPerListing = 5;

    private static readonly UploadRule Rule = new(
        new Dictionary<string, string> { ["image/jpeg"] = ".jpg", ["image/png"] = ".png", ["image/webp"] = ".webp" },
        MaxBytes,
        "Only JPEG, PNG or WebP images are accepted.");

    public static string ExtensionFor(string contentType) => Rule.ExtensionFor(contentType);

    /// <summary>Returns an error message, or null when the file is acceptable.</summary>
    public static string? Validate(string contentType, long length) => Rule.Validate(contentType, length);
}
