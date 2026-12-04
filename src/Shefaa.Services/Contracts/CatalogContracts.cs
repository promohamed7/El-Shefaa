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

// ---- Catalog administration (BE2-16) ----

/// <summary>An active ingredient as the admin sees it: whether it is banned and how many medicines contain it.</summary>
public record IngredientDto(int Id, string Name, bool IsBanned, int MedicineCount);

public record AddIngredientRequest(string Name);

/// <summary>The result of a ban: how many open listings were cancelled because their medicine contains the ingredient.</summary>
public record BanResultDto(int ActiveIngredientId, int CancelledListings);

public record SaveCategoryRequest(string Name, bool RequiresPrescription);

public record SaveMedicineIngredient(int ActiveIngredientId, string Strength);

public record SaveMedicineRequest(string BrandName, int CategoryId, bool IsColdChain, IReadOnlyList<SaveMedicineIngredient> Ingredients);
