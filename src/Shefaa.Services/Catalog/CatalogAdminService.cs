using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Audit;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings.State;

namespace Shefaa.Services.Catalog;

/// <summary>Admin management of the catalog and the banned list (BE2-16, FR-046, FR-012). Every change is audited.</summary>
public interface ICatalogAdminService
{
    /// <summary>Ingredients by name (first 200), optionally only the banned ones or only the allowed ones.</summary>
    Task<IReadOnlyList<IngredientDto>> ListIngredientsAsync(string? query, bool? banned = null, CancellationToken ct = default);

    Task<IngredientDto> AddIngredientAsync(string adminId, string name, CancellationToken ct = default);

    /// <summary>Bans an ingredient. Open listings of medicines that contain it are cancelled at once.</summary>
    Task<BanResultDto> BanAsync(string adminId, int ingredientId, CancellationToken ct = default);

    /// <summary>Lifts a ban. Cancelled listings stay cancelled; donors can list again.</summary>
    Task UnbanAsync(string adminId, int ingredientId, CancellationToken ct = default);

    Task<CategoryDto> AddCategoryAsync(string adminId, SaveCategoryRequest request, CancellationToken ct = default);

    Task<CategoryDto> UpdateCategoryAsync(string adminId, int categoryId, SaveCategoryRequest request, CancellationToken ct = default);

    Task<MedicineDto> AddMedicineAsync(string adminId, SaveMedicineRequest request, CancellationToken ct = default);

    Task<MedicineDto> UpdateMedicineAsync(string adminId, int medicineId, SaveMedicineRequest request, CancellationToken ct = default);
}

/// <inheritdoc />
public class CatalogAdminService(IUnitOfWork uow, ICatalogService catalog, IAuditService audit) : ICatalogAdminService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<IngredientDto>> ListIngredientsAsync(string? query, bool? banned = null, CancellationToken ct = default)
    {
        var bans = uow.Repository<BannedSubstance>().Query();
        var ingredients = uow.Repository<ActiveIngredient>().Query();
        var term = query?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(term)) ingredients = ingredients.Where(i => i.Name.ToLower().Contains(term));
        if (banned is not null) ingredients = ingredients.Where(i => bans.Any(b => b.ActiveIngredientId == i.Id) == banned);

        return await ingredients
            .OrderBy(i => i.Name)
            .Take(200)
            .Select(i => new IngredientDto(
                i.Id,
                i.Name,
                bans.Any(b => b.ActiveIngredientId == i.Id),
                uow.Repository<MedicineIngredient>().Query().Count(m => m.ActiveIngredientId == i.Id)))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IngredientDto> AddIngredientAsync(string adminId, string name, CancellationToken ct = default)
    {
        name = name.Trim();
        if (await uow.Repository<ActiveIngredient>().Query().AnyAsync(i => i.Name.ToLower() == name.ToLower(), ct))
        {
            throw new ConflictException("An ingredient with this name already exists.");
        }

        var ingredient = new ActiveIngredient { Name = name };
        await uow.Repository<ActiveIngredient>().AddAsync(ingredient, ct);
        await uow.SaveChangesAsync(ct);
        await audit.RecordAsync(adminId, "Catalog:AddIngredient", nameof(ActiveIngredient), ingredient.Id.ToString(), ct);
        await uow.SaveChangesAsync(ct);
        return new IngredientDto(ingredient.Id, ingredient.Name, false, 0);
    }

    /// <inheritdoc />
    public async Task<BanResultDto> BanAsync(string adminId, int ingredientId, CancellationToken ct = default)
    {
        await FindIngredientAsync(ingredientId, ct);
        if (await uow.Repository<BannedSubstance>().Query().AnyAsync(b => b.ActiveIngredientId == ingredientId, ct))
        {
            throw new ConflictException("This ingredient is already banned.");
        }

        await uow.Repository<BannedSubstance>().AddAsync(new BannedSubstance { ActiveIngredientId = ingredientId }, ct);

        // FR-012 applies to listings already out there too: a banned medicine must not change hands.
        var open = await uow.Repository<DonationListing>().Query()
            .Where(l => l.Medicine != null
                        && l.Medicine.Ingredients.Any(i => i.ActiveIngredientId == ingredientId)
                        && l.Status != ListingStatus.Completed
                        && l.Status != ListingStatus.Cancelled
                        && l.Status != ListingStatus.Expired)
            .ToListAsync(ct);
        foreach (var listing in open)
        {
            ListingStateMachine.Transition(listing, ListingStatus.Cancelled);
        }

        await audit.RecordAsync(adminId, $"Catalog:Ban (cancelled {open.Count} listings)", nameof(ActiveIngredient), ingredientId.ToString(), ct);
        await uow.SaveChangesAsync(ct);
        return new BanResultDto(ingredientId, open.Count);
    }

    /// <inheritdoc />
    public async Task UnbanAsync(string adminId, int ingredientId, CancellationToken ct = default)
    {
        var ban = await uow.Repository<BannedSubstance>().Query().FirstOrDefaultAsync(b => b.ActiveIngredientId == ingredientId, ct)
                  ?? throw new NotFoundException("This ingredient is not banned.");
        uow.Repository<BannedSubstance>().Remove(ban);
        await audit.RecordAsync(adminId, "Catalog:Unban", nameof(ActiveIngredient), ingredientId.ToString(), ct);
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<CategoryDto> AddCategoryAsync(string adminId, SaveCategoryRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        await EnsureCategoryNameFreeAsync(name, null, ct);
        var category = new Category { Name = name, RequiresPrescription = request.RequiresPrescription };
        await uow.Repository<Category>().AddAsync(category, ct);
        await uow.SaveChangesAsync(ct);
        await audit.RecordAsync(adminId, "Catalog:AddCategory", nameof(Category), category.Id.ToString(), ct);
        await uow.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.RequiresPrescription);
    }

    /// <inheritdoc />
    public async Task<CategoryDto> UpdateCategoryAsync(string adminId, int categoryId, SaveCategoryRequest request, CancellationToken ct = default)
    {
        var category = await uow.Repository<Category>().Query().FirstOrDefaultAsync(c => c.Id == categoryId, ct)
                       ?? throw new NotFoundException("Category not found.");
        var name = request.Name.Trim();
        await EnsureCategoryNameFreeAsync(name, categoryId, ct);
        category.Name = name;
        category.RequiresPrescription = request.RequiresPrescription;
        await audit.RecordAsync(adminId, "Catalog:UpdateCategory", nameof(Category), categoryId.ToString(), ct);
        await uow.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.RequiresPrescription);
    }

    /// <inheritdoc />
    public async Task<MedicineDto> AddMedicineAsync(string adminId, SaveMedicineRequest request, CancellationToken ct = default)
    {
        var medicine = new Medicine();
        await ApplyAsync(medicine, request, null, ct);
        await uow.Repository<Medicine>().AddAsync(medicine, ct);
        await uow.SaveChangesAsync(ct);
        await audit.RecordAsync(adminId, "Catalog:AddMedicine", nameof(Medicine), medicine.Id.ToString(), ct);
        await uow.SaveChangesAsync(ct);
        return await catalog.GetMedicineAsync(medicine.Id, ct);
    }

    /// <inheritdoc />
    public async Task<MedicineDto> UpdateMedicineAsync(string adminId, int medicineId, SaveMedicineRequest request, CancellationToken ct = default)
    {
        var medicine = await uow.Repository<Medicine>().Query()
                           .Include(m => m.Ingredients)
                           .FirstOrDefaultAsync(m => m.Id == medicineId, ct)
                       ?? throw new NotFoundException("Medicine not found.");
        await ApplyAsync(medicine, request, medicineId, ct);
        await audit.RecordAsync(adminId, "Catalog:UpdateMedicine", nameof(Medicine), medicineId.ToString(), ct);
        await uow.SaveChangesAsync(ct);
        return await catalog.GetMedicineAsync(medicineId, ct);
    }

    private async Task ApplyAsync(Medicine medicine, SaveMedicineRequest request, int? medicineId, CancellationToken ct)
    {
        var brand = request.BrandName.Trim();
        if (await uow.Repository<Medicine>().Query().AnyAsync(m => m.BrandName.ToLower() == brand.ToLower() && m.Id != medicineId, ct))
        {
            throw new ConflictException("A medicine with this brand name already exists.");
        }

        if (!await uow.Repository<Category>().Query().AnyAsync(c => c.Id == request.CategoryId, ct))
        {
            throw new NotFoundException("Category not found.");
        }

        var ids = request.Ingredients.Select(i => i.ActiveIngredientId).Distinct().ToList();
        var known = await uow.Repository<ActiveIngredient>().Query().CountAsync(i => ids.Contains(i.Id), ct);
        if (known != ids.Count)
        {
            throw new NotFoundException("One or more ingredients were not found.");
        }

        medicine.BrandName = brand;
        medicine.CategoryId = request.CategoryId;
        medicine.IsColdChain = request.IsColdChain;
        // Strength keeps one format ("500 mg") so alternatives can be compared (FR-019).
        medicine.Ingredients.Clear();
        medicine.Ingredients.AddRange(request.Ingredients.Select(i => new MedicineIngredient
        {
            ActiveIngredientId = i.ActiveIngredientId,
            Strength = i.Strength.Trim(),
        }));
    }

    private async Task EnsureCategoryNameFreeAsync(string name, int? categoryId, CancellationToken ct)
    {
        if (await uow.Repository<Category>().Query().AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.Id != categoryId, ct))
        {
            throw new ConflictException("A category with this name already exists.");
        }
    }

    private async Task<ActiveIngredient> FindIngredientAsync(int id, CancellationToken ct) =>
        await uow.Repository<ActiveIngredient>().Query().FirstOrDefaultAsync(i => i.Id == id, ct)
        ?? throw new NotFoundException("Ingredient not found.");
}
