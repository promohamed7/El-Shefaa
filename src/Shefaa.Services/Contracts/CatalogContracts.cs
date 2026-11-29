namespace Shefaa.Services.Contracts;

// ---- Medicine catalog (BE2-01) ----
public record CategoryDto(int Id, string Name, bool RequiresPrescription);

public record EquipmentTypeDto(int Id, string Name);

public record MedicineIngredientDto(int ActiveIngredientId, string Name, string Strength);

public record MedicineDto(
    int Id,
    string BrandName,
    int CategoryId,
    string CategoryName,
    bool RequiresPrescription,
    bool IsColdChain,
    IReadOnlyList<MedicineIngredientDto> Ingredients);

/// <summary>A medicine with the same active ingredients and strengths, and how many listings of it are available now (FR-019).</summary>
public record AlternativeMedicineDto(MedicineDto Medicine, int AvailableListings);