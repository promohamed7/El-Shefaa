using Shefaa.Core.Interfaces;

namespace Shefaa.Services.Storage;

/// <summary>Development storage that keeps files on the local disk and serves them through /api/files.</summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Shefaa", "uploads");

    private readonly string _privateRoot = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Shefaa", "private");

    public LocalFileStorage()
    {
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(_privateRoot);
    }

    /// <inheritdoc />
    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
    {
        var name = Guid.NewGuid().ToString("N") + extension;
        await using var file = File.Create(Path.Combine(_root, name));
        await content.CopyToAsync(file, ct);
        return "/api/files/" + name;
    }

    /// <inheritdoc />
    public Task<Stream?> OpenReadAsync(string name, CancellationToken ct = default)
    {
        // GetFileName drops any folder part, so a name like "..\\secret" cannot leave the upload folder.
        var path = Path.Combine(_root, Path.GetFileName(name));
        return Task.FromResult<Stream?>(File.Exists(path) ? File.OpenRead(path) : null);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string url, CancellationToken ct = default)
    {
        var path = Path.Combine(_root, Path.GetFileName(url));
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task<string> SavePrivateAsync(Stream content, string extension, CancellationToken ct = default)
    {
        var key = Guid.NewGuid().ToString("N") + extension;
        await using var file = File.Create(Path.Combine(_privateRoot, key));
        await content.CopyToAsync(file, ct);
        return key;
    }

    /// <inheritdoc />
    public Task<Stream?> OpenPrivateReadAsync(string key, CancellationToken ct = default)
    {
        var path = Path.Combine(_privateRoot, Path.GetFileName(key));
        return Task.FromResult<Stream?>(File.Exists(path) ? File.OpenRead(path) : null);
    }

    /// <inheritdoc />
    public Task DeletePrivateAsync(string key, CancellationToken ct = default)
    {
        var path = Path.Combine(_privateRoot, Path.GetFileName(key));
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }
}