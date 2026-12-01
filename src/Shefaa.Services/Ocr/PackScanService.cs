using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Ocr;

/// <summary>Text read from an image and how sure the reader is (0 to 100).</summary>
public record OcrText(string Text, float Confidence);

/// <summary>Reads the text of an image. The Tesseract implementation lives in Shefaa.API; another engine can replace it.</summary>
public interface IImageTextReader
{
    Task<OcrText> ReadAsync(Stream image, CancellationToken ct = default);
}

/// <summary>Reads a medicine pack photo and suggests the medicine, strength and expiry date (BE2-14).</summary>
public interface IPackScanService
{
    Task<PackScanDto> ScanAsync(Stream image, CancellationToken ct = default);
}

/// <inheritdoc />
public class PackScanService(IUnitOfWork uow, IImageTextReader reader) : IPackScanService
{
    /// <inheritdoc />
    public async Task<PackScanDto> ScanAsync(Stream image, CancellationToken ct = default)
    {
        var ocr = await reader.ReadAsync(image, ct);

        var medicines = await uow.Repository<Medicine>().Query()
            .Include(m => m.Ingredients).ThenInclude(i => i.ActiveIngredient)
            .ToListAsync(ct);

        var catalog = medicines
            .Select(m => new CatalogEntry(
                m.Id,
                m.BrandName,
                m.Ingredients.Select(i => (i.ActiveIngredient!.Name, i.Strength)).ToList()))
            .ToList();

        var parsed = PackTextParser.Parse(ocr.Text, catalog);

        return new PackScanDto(
            parsed.MedicineId,
            parsed.MedicineName,
            parsed.MatchedBy,
            parsed.Strengths,
            parsed.ExpiryDate,
            parsed.Candidates.Select(c => new MedicineCandidateDto(c.Id, c.BrandName)).ToList(),
            ocr.Confidence,
            ocr.Text.Trim());
    }
}