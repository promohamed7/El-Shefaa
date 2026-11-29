using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;

namespace Shefaa.Data.Seed;

/// <summary>
/// Seeds the medicine catalog (BE2-01). DEVELOPMENT DATA: a medical reviewer must approve
/// the medicines, prescription flags and the banned list before production.
/// Safe to run on every start: rows that already exist are skipped.
/// </summary>
public static class CatalogSeeder
{
    private sealed record MedicineSeed(string Brand, string Category, bool IsColdChain, (string Ingredient, string Strength)[] Ingredients);

    private static readonly (string Name, bool RequiresPrescription)[] CategorySeeds =
    [
        ("Pain and Fever", false),
        ("Cold and Allergy", false),
        ("Digestive", false),
        ("Vitamins and Supplements", false),
        ("Antibiotics", true),
        ("Diabetes", true),
        ("Blood Pressure and Heart", true),
    ];

    private static readonly string[] EquipmentSeeds =
    [
        "Wheelchair", "Crutches", "Walking cane", "Walking frame", "Nebulizer",
        "Blood pressure monitor", "Glucometer", "Oxygen concentrator", "Hospital bed",
    ];

    // Banned (controlled) ingredients. Any medicine containing one is blocked (FR-012).
    private static readonly string[] BannedSeeds =
        ["Tramadol", "Morphine", "Codeine", "Fentanyl", "Diazepam", "Alprazolam"];

    // Strength format: "<number> <unit>", always the same shape, so alternatives can be compared (FR-019).
    private static readonly MedicineSeed[] MedicineSeeds =
    [
        new("Panadol", "Pain and Fever", false, [("Paracetamol", "500 mg")]),
        new("Brufen", "Pain and Fever", false, [("Ibuprofen", "400 mg")]),
        new("Cataflam", "Pain and Fever", false, [("Diclofenac", "50 mg")]),
        new("Adol", "Pain and Fever", false, [("Paracetamol", "500 mg")]),
        new("Cetal", "Pain and Fever", false, [("Paracetamol", "500 mg")]),
        new("Paramol 1000", "Pain and Fever", false, [("Paracetamol", "1000 mg")]),
        new("Claritine", "Cold and Allergy", false, [("Loratadine", "10 mg")]),
        new("Controloc", "Digestive", false, [("Pantoprazole", "40 mg")]),
        new("Folic Acid", "Vitamins and Supplements", false, [("Folic acid", "5 mg")]),
        new("Augmentin", "Antibiotics", false, [("Amoxicillin", "875 mg"), ("Clavulanic acid", "125 mg")]),
        new("Flemoxin", "Antibiotics", false, [("Amoxicillin", "500 mg")]),
        new("Zithromax", "Antibiotics", false, [("Azithromycin", "500 mg")]),
        new("Glucophage", "Diabetes", false, [("Metformin", "500 mg")]),
        new("Lantus", "Diabetes", true, [("Insulin glargine", "100 IU/ml")]),
        new("Concor", "Blood Pressure and Heart", false, [("Bisoprolol", "5 mg")]),
        new("Norvasc", "Blood Pressure and Heart", false, [("Amlodipine", "5 mg")]),
    ];

    /// <summary>Adds the missing catalog rows. Order matters: parents first, then rows that point at them.</summary>
    public static async Task SeedAsync(ShefaaDbContext db, CancellationToken ct = default)
    {
        // 1) Parents: categories, ingredients, equipment types.
        var categories = await db.Categories.Select(c => c.Name).ToListAsync(ct);
        foreach (var (name, requiresPrescription) in CategorySeeds.Where(c => !categories.Contains(c.Name)))
        {
            db.Categories.Add(new Category { Name = name, RequiresPrescription = requiresPrescription });
        }

        var ingredientNames = MedicineSeeds
            .SelectMany(m => m.Ingredients.Select(i => i.Ingredient))
            .Concat(BannedSeeds)
            .Distinct();
        var ingredients = await db.ActiveIngredients.Select(i => i.Name).ToListAsync(ct);
        foreach (var name in ingredientNames.Where(n => !ingredients.Contains(n)))
        {
            db.ActiveIngredients.Add(new ActiveIngredient { Name = name });
        }

        var equipment = await db.EquipmentTypes.Select(e => e.Name).ToListAsync(ct);
        foreach (var name in EquipmentSeeds.Where(n => !equipment.Contains(n)))
        {
            db.EquipmentTypes.Add(new EquipmentType { Name = name });
        }

        await db.SaveChangesAsync(ct);

        // 2) Ids are known only after the first save.
        var categoryIds = await db.Categories.ToDictionaryAsync(c => c.Name, c => c.Id, ct);
        var ingredientIds = await db.ActiveIngredients.ToDictionaryAsync(i => i.Name, i => i.Id, ct);

        // 3) Banned list.
        var banned = await db.BannedSubstances.Select(b => b.ActiveIngredientId).ToListAsync(ct);
        foreach (var name in BannedSeeds.Where(n => !banned.Contains(ingredientIds[n])))
        {
            db.BannedSubstances.Add(new BannedSubstance { ActiveIngredientId = ingredientIds[name] });
        }

        // 4) Medicines with their ingredients (MedicineId is filled in by EF).
        var medicines = await db.Medicines.Select(m => m.BrandName).ToListAsync(ct);
        foreach (var seed in MedicineSeeds.Where(m => !medicines.Contains(m.Brand)))
        {
            db.Medicines.Add(new Medicine
            {
                BrandName = seed.Brand,
                CategoryId = categoryIds[seed.Category],
                IsColdChain = seed.IsColdChain,
                Ingredients = seed.Ingredients
                    .Select(i => new MedicineIngredient
                    {
                        ActiveIngredientId = ingredientIds[i.Ingredient],
                        Strength = i.Strength,
                    })
                    .ToList(),
            });
        }

        await db.SaveChangesAsync(ct);
    }
}