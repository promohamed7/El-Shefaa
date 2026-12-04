using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Enums;
using Shefaa.Services.Audit;
using Shefaa.Services.Catalog;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Xunit;

namespace Shefaa.Tests.Integration;

public class CatalogAdminIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly CatalogAdminService _admin;

    public CatalogAdminIntegrationTests()
    {
        _t.SeedCatalog();
        _t.AddUserAsync("donor", "Test Donor").GetAwaiter().GetResult();
        _t.AddUserAsync("admin", "Admin").GetAwaiter().GetResult();
        _admin = new CatalogAdminService(_t.Uow, _t.Catalog(), new AuditService(_t.Uow));
    }

    public void Dispose() => _t.Dispose();

    private Task<int> IngredientIdAsync(string name) =>
        _t.Db.ActiveIngredients.Where(i => i.Name == name).Select(i => i.Id).SingleAsync();

    [Fact]
    public async Task Ban_cancels_open_listings_of_medicines_with_the_ingredient_and_blocks_new_ones()
    {
        var open = await _t.AddListingAsync("donor", "Panadol");
        var requested = await _t.AddListingAsync("donor", "Adol", status: ListingStatus.Requested);
        var done = await _t.AddListingAsync("donor", "Cetal", status: ListingStatus.Completed);
        var other = await _t.AddListingAsync("donor", "Brufen");
        var paracetamol = await IngredientIdAsync("Paracetamol");

        var result = await _admin.BanAsync("admin", paracetamol);

        Assert.Equal(2, result.CancelledListings);
        _t.Fresh();
        var statuses = await _t.Db.DonationListings.ToDictionaryAsync(l => l.Id, l => l.Status);
        Assert.Equal(ListingStatus.Cancelled, statuses[open.Id]);
        Assert.Equal(ListingStatus.Cancelled, statuses[requested.Id]);
        Assert.Equal(ListingStatus.Completed, statuses[done.Id]);
        Assert.Equal(ListingStatus.Available, statuses[other.Id]);
        Assert.True(await _t.Catalog().IsBannedAsync(await _t.MedicineIdAsync("Panadol")));
        Assert.Contains(await _t.Db.AuditLogs.ToListAsync(), a => a.Action.StartsWith("Catalog:Ban"));
    }

    [Fact]
    public async Task Ban_twice_conflicts_and_unban_lifts_it()
    {
        var paracetamol = await IngredientIdAsync("Paracetamol");
        await _admin.BanAsync("admin", paracetamol);

        await Assert.ThrowsAsync<ConflictException>(() => _admin.BanAsync("admin", paracetamol));

        await _admin.UnbanAsync("admin", paracetamol);
        Assert.False(await _t.Catalog().IsBannedAsync(await _t.MedicineIdAsync("Panadol")));
        await Assert.ThrowsAsync<NotFoundException>(() => _admin.UnbanAsync("admin", paracetamol));
    }

    [Fact]
    public async Task Ingredients_show_ban_state_and_medicine_count()
    {
        var list = await _admin.ListIngredientsAsync("a");

        Assert.Contains(list, i => i.Name == "Tramadol" && i.IsBanned);
        Assert.Contains(list, i => i.Name == "Paracetamol" && !i.IsBanned && i.MedicineCount == 4);

        var bannedOnly = await _admin.ListIngredientsAsync(null, banned: true);
        Assert.Equal(6, bannedOnly.Count);
        Assert.All(bannedOnly, i => Assert.True(i.IsBanned));
        Assert.DoesNotContain(await _admin.ListIngredientsAsync(null, banned: false), i => i.IsBanned);
    }

    [Fact]
    public async Task Add_medicine_saves_ingredients_and_it_shows_up_as_an_alternative()
    {
        var category = await _t.Db.Categories.Where(c => c.Name == "Pain and Fever").Select(c => c.Id).SingleAsync();
        var paracetamol = await IngredientIdAsync("Paracetamol");

        var added = await _admin.AddMedicineAsync("admin", new SaveMedicineRequest(
            "Abimol", category, false, [new SaveMedicineIngredient(paracetamol, " 500 mg ")]));

        Assert.Equal("500 mg", Assert.Single(added.Ingredients).Strength);
        var alternatives = await _t.Catalog().GetAlternativesAsync(await _t.MedicineIdAsync("Panadol"));
        Assert.Contains(alternatives, a => a.Medicine.BrandName == "Abimol");
    }

    [Fact]
    public async Task Add_medicine_rejects_a_taken_name_and_unknown_ingredients()
    {
        var category = await _t.Db.Categories.Select(c => c.Id).FirstAsync();
        var paracetamol = await IngredientIdAsync("Paracetamol");

        await Assert.ThrowsAsync<ConflictException>(() => _admin.AddMedicineAsync("admin",
            new SaveMedicineRequest("Panadol", category, false, [new SaveMedicineIngredient(paracetamol, "500 mg")])));
        await Assert.ThrowsAsync<NotFoundException>(() => _admin.AddMedicineAsync("admin",
            new SaveMedicineRequest("New", category, false, [new SaveMedicineIngredient(99_999, "1 mg")])));
    }

    [Fact]
    public async Task Update_medicine_replaces_the_ingredient_list()
    {
        var id = await _t.MedicineIdAsync("Brufen");
        var category = await _t.Db.Medicines.Where(m => m.Id == id).Select(m => m.CategoryId).SingleAsync();
        var paracetamol = await IngredientIdAsync("Paracetamol");
        var ibuprofen = await IngredientIdAsync("Ibuprofen");

        var updated = await _admin.UpdateMedicineAsync("admin", id, new SaveMedicineRequest("Brufen Plus", category, true,
            [new SaveMedicineIngredient(ibuprofen, "200 mg"), new SaveMedicineIngredient(paracetamol, "500 mg")]));

        Assert.Equal("Brufen Plus", updated.BrandName);
        Assert.True(updated.IsColdChain);
        Assert.Equal(2, updated.Ingredients.Count);
        _t.Fresh();
        Assert.Equal(2, await _t.Db.Set<Shefaa.Core.Entities.MedicineIngredient>().CountAsync(i => i.MedicineId == id));
    }

    [Fact]
    public async Task Categories_are_unique_by_name()
    {
        var added = await _admin.AddCategoryAsync("admin", new SaveCategoryRequest("Skin", false));
        await Assert.ThrowsAsync<ConflictException>(() =>
            _admin.AddCategoryAsync("admin", new SaveCategoryRequest("Antibiotics", true)));

        var updated = await _admin.UpdateCategoryAsync("admin", added.Id, new SaveCategoryRequest("Skin care", true));
        Assert.True(updated.RequiresPrescription);
    }
}
