namespace Shefaa.Services.Contracts;

// ---- Medicine-pack OCR (BE2-14) ----

/// <summary>A catalog medicine that might be the one on the pack.</summary>
public record MedicineCandidateDto(int Id, string BrandName);

/// <summary>
/// What was read from a medicine pack photo. Everything is a suggestion for the donor to confirm.
/// <c>MedicineId</c> is set only when one medicine matched clearly; otherwise look at <c>Candidates</c>.
/// </summary>
public record PackScanDto(
    int? MedicineId,
    string? MedicineName,
    string? MatchedBy,
    IReadOnlyList<string> Strengths,
    DateOnly? ExpiryDate,
    IReadOnlyList<MedicineCandidateDto> Candidates,
    float Confidence,
    string RawText);