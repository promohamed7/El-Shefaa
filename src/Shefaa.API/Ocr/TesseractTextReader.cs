using Shefaa.Services.Common;
using Shefaa.Services.Ocr;
using Tesseract;

namespace Shefaa.API.Ocr;

/// <summary>
/// Reads image text with Tesseract (BE2-14). It needs eng.traineddata in the folder given by
/// "Ocr:TessdataPath", by default %LOCALAPPDATA%\Shefaa\tessdata.
/// </summary>
public class TesseractTextReader(IConfiguration config) : IImageTextReader
{
    private readonly string _dataPath = config["Ocr:TessdataPath"]
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Shefaa", "tessdata");

    /// <inheritdoc />
    public async Task<OcrText> ReadAsync(Stream image, CancellationToken ct = default)
    {
        if (!File.Exists(Path.Combine(_dataPath, "eng.traineddata")))
        {
            throw new InvalidOperationException($"Tesseract language data (eng.traineddata) was not found in {_dataPath}.");
        }

        using var buffer = new MemoryStream();
        await image.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();

        // The engine is not thread-safe, so each request gets its own. Reading is CPU work, so it runs off the request thread.
        return await Task.Run(() =>
        {
            try
            {
                using var engine = new TesseractEngine(_dataPath, "eng", EngineMode.Default);
                using var pix = Pix.LoadFromMemory(bytes);
                using var page = engine.Process(pix);
                return new OcrText(page.GetText() ?? string.Empty, page.GetMeanConfidence() * 100);
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or TesseractException)
            {
                throw new BusinessRuleException("The image could not be read.");
            }
        }, ct);
    }
}