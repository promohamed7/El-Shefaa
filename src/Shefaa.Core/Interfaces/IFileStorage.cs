namespace Shefaa.Core.Interfaces;

/// <summary>Stores uploaded files. The local implementation is used until Azure Blob is set up (BE1-17).</summary>
public interface IFileStorage
{
    /// <summary>Saves the stream and returns the URL the file is served from.</summary>
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);

    /// <summary>Opens a stored file by name, or returns null when it does not exist.</summary>
    Task<Stream?> OpenReadAsync(string name, CancellationToken ct = default);

    /// <summary>Deletes the file behind a URL returned by <see cref="SaveAsync"/>. Missing files are ignored.</summary>
    Task DeleteAsync(string url, CancellationToken ct = default);
}