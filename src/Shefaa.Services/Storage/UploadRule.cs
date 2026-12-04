namespace Shefaa.Services.Storage;

/// <summary>
/// One set of upload limits: accepted content types (with the file extension to store), maximum size and the
/// wording of the type error. Listing photos (<c>ImageRules</c>, BE2) and consultation files (<c>AttachmentRules</c>,
/// BE3-01) are two instances of it, so the checks are written once.
/// </summary>
public sealed class UploadRule(IReadOnlyDictionary<string, string> extensions, long maxBytes, string typeError)
{
    private readonly Dictionary<string, string> _extensions = new(extensions, StringComparer.OrdinalIgnoreCase);

    /// <summary>Largest accepted file in bytes.</summary>
    public long MaxBytes { get; } = maxBytes;

    /// <summary>The stored file extension for an accepted content type.</summary>
    public string ExtensionFor(string contentType) => _extensions[contentType];

    /// <summary>Returns an error message, or null when the file is acceptable.</summary>
    public string? Validate(string contentType, long length)
    {
        if (!_extensions.ContainsKey(contentType)) return typeError;
        if (length <= 0) return "The file is empty.";
        if (length > MaxBytes) return $"The file must be {MaxBytes / (1024 * 1024)} MB or smaller.";
        return null;
    }
}
