using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Core.Enums;
using Shefaa.Services.Listings.State;

namespace Shefaa.Services.Catalog;

/// <summary>Read and search access to the medicine catalog, plus the banned-substance check (BE2-01).</summary>
public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EquipmentTypeDto>> ListEquipmentTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<MedicineDto>> SearchMedicinesAsync(string? query, int? categoryId, int page, int pageSize, CancellationToken ct = default);

    Task<MedicineDto> GetMedicineAsync(int medicineId, CancellationToken ct = default);

    /// <summary>Names of the medicine's ingredients that are on the banned list (empty when none). FR-012.</summary>
    Task<IReadOnlyList<string>> GetBannedIngredientNamesAsync(int medicineId, CancellationToken ct = default);

    /// <summary>True when any ingredient of the medicine is banned. FR-012, D-03.</summary>
    Task<bool> IsBannedAsync(int medicineId, CancellationToken ct = default);

    /// <summary>Other medicines with exactly the same active ingredients and strengths, with their available listing counts (FR-019).</summary>
    Task<IReadOnlyList<AlternativeMedicineDto>> GetAlternativesAsync(int medicineId, CancellationToken ct = default);
}

/// <inheritdoc />
public class CatalogService(IUnitOfWork uow) : ICatalogService
{
    private const int MaxPageSize = 50;

    private static readonly Expression<Func<Medicine, MedicineDto>> ToDto = m => new MedicineDto(
        m.Id,
        m.BrandName,
        m.CategoryId,
        m.Category!.Name,
        m.Category.RequiresPrescription,
        m.IsColdChain,
        m.Ingredients
            .OrderBy(i => i.ActiveIngredient!.Name)
            .Select(i => new MedicineIngredientDto(i.ActiveIngredientId, i.ActiveIngredient!.Name, i.Strength))
            .ToList());

    /// <inheritdoc />
    public async Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken ct = default)
        => await uow.Repository<Category>().Query()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.RequiresPrescription))
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<EquipmentTypeDto>> ListEquipmentTypesAsync(CancellationToken ct = default)
        => await uow.Repository<EquipmentType>().Query()
            .OrderBy(e => e.Name)
            .Select(e => new EquipmentTypeDto(e.Id, e.Name))
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<MedicineDto>> SearchMedicinesAsync(
        string? query, int? categoryId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var medicines = uow.Repository<Medicine>().Query();

        if (categoryId is not null)
        {
            medicines = medicines.Where(m => m.CategoryId == categoryId);
        }

        // Matches the brand name or the name of any active ingredient (FR-017).
        var term = query?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(term))
        {
            medicines = medicines.Where(m =>
                m.BrandName.ToLower().Contains(term) ||
                m.Ingredients.Any(i => i.ActiveIngredient!.Name.ToLower().Contains(term)));
        }

        return await medicines
            .OrderBy(m => m.BrandName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDto)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<MedicineDto> GetMedicineAsync(int medicineId, CancellationToken ct = default)
        => await uow.Repository<Medicine>().Query()
               .Where(m => m.Id == medicineId)
               .Select(ToDto)
               .FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException("Medicine not found.");

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetBannedIngredientNamesAsync(int medicineId, CancellationToken ct = default)
    {
        var banned = uow.Repository<BannedSubstance>().Query();

        return await uow.Repository<MedicineIngredient>().Query()
            .Where(i => i.MedicineId == medicineId && banned.Any(b => b.ActiveIngredientId == i.ActiveIngredientId))
            .Select(i => i.ActiveIngredient!.Name)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<bool> IsBannedAsync(int medicineId, CancellationToken ct = default)
    {
        var banned = uow.Repository<BannedSubstance>().Query();

        return await uow.Repository<MedicineIngredient>().Query()
            .AnyAsync(i => i.MedicineId == medicineId && banned.Any(b => b.ActiveIngredientId == i.ActiveIngredientId), ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AlternativeMedicineDto>> GetAlternativesAsync(int medicineId, CancellationToken ct = default)
    {
        var source = await uow.Repository<Medicine>().Query()
                         .Include(m => m.Ingredients)
                         .FirstOrDefaultAsync(m => m.Id == medicineId, ct)
                     ?? throw new NotFoundException("Medicine not found.");

        var wanted = source.Ingredients.Select(i => (i.ActiveIngredientId, Normalize(i.Strength))).ToHashSet();
        var ingredientIds = source.Ingredients.Select(i => i.ActiveIngredientId).ToList();

        // SQL keeps medicines sharing at least one ingredient; the exact set comparison happens in memory.
        var candidates = await uow.Repository<Medicine>().Query()
            .Include(m => m.Ingredients)
            .Where(m => m.Id != medicineId && m.Ingredients.Any(i => ingredientIds.Contains(i.ActiveIngredientId)))
            .ToListAsync(ct);

        var matchIds = candidates
            .Where(m => m.Ingredients.Select(i => (i.ActiveIngredientId, Normalize(i.Strength))).ToHashSet().SetEquals(wanted))
            .Select(m => m.Id)
            .ToList();

        if (matchIds.Count == 0) return [];

        var visible = Enum.GetValues<ListingStatus>().Where(s => ListingStateMachine.For(s).IsVisibleInSearch).ToList();
        var counts = await uow.Repository<DonationListing>().Query()
            .Where(l => l.MedicineId != null && matchIds.Contains(l.MedicineId.Value)
                        && visible.Contains(l.Status) && l.Images.Count >= 2)
            .GroupBy(l => l.MedicineId!.Value)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, ct);

        var medicines = await uow.Repository<Medicine>().Query()
            .Where(m => matchIds.Contains(m.Id))
            .OrderBy(m => m.BrandName)
            .Select(ToDto)
            .ToListAsync(ct);

        return medicines.Select(m => new AlternativeMedicineDto(m, counts.GetValueOrDefault(m.Id))).ToList();
    }

    /// <summary>"500 mg", "500mg" and "500 MG" count as the same strength.</summary>
    private static string Normalize(string strength) =>
        new string(strength.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
}