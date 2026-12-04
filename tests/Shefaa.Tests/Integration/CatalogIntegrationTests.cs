using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Services.Common;
using Xunit;

namespace Shefaa.Tests.Integration;

public class CatalogIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public CatalogIntegrationTests() => _t.SeedCatalog();

    public void Dispose() => _t.Dispose();

    [Fact]
    public async Task Search_ByBrandName_FindsTheMedicine()
    {
        // SQLite compares text case-sensitively; SQL Server (default collation) does not, so the exact case is used here.
        var found = await _t.Catalog().SearchMedicinesAsync("Panadol", null, 1, 20);

        Assert.Contains(found, m => m.BrandName == "Panadol");
    }

    [Fact]
    public async Task Search_ByActiveIngredient_FindsEveryMedicineWithIt()
    {
        // SQLite compares text case-sensitively; SQL Server (default collation) does not, so the exact case is used here.
        var found = await _t.Catalog().SearchMedicinesAsync("Paracetamol", null, 1, 20);

        Assert.Equal(["Adol", "Cetal", "Panadol", "Paramol 1000"], found.Select(m => m.BrandName));
    }

    [Fact]
    public async Task Search_InACategory_ReturnsOnlyThatCategory()
    {
        var category = await _t.Db.Categories.SingleAsync(c => c.Name == "Pain and Fever");

        var found = await _t.Catalog().SearchMedicinesAsync(null, category.Id, 1, 50);

        Assert.NotEmpty(found);
        Assert.All(found, m => Assert.Equal("Pain and Fever", m.CategoryName));
        Assert.Contains(found, m => m.BrandName == "Brufen");
    }

    [Fact]
    public async Task Search_PageSize_IsRespected()
    {
        var found = await _t.Catalog().SearchMedicinesAsync(null, null, 1, 3);

        Assert.Equal(3, found.Count);
    }

    [Fact]
    public async Task Alternatives_HaveTheSameIngredientsAndStrengths()
    {
        var panadol = await _t.MedicineIdAsync("Panadol");

        var alternatives = await _t.Catalog().GetAlternativesAsync(panadol);

        // Paramol 1000 has the same ingredient with another strength; Brufen has another ingredient.
        Assert.Equal(["Adol", "Cetal"], alternatives.Select(a => a.Medicine.BrandName));
    }

    [Fact]
    public async Task Alternatives_IgnoreSpacesAndCaseInTheStrength()
    {
        var adol = await _t.Db.MedicineIngredients.Include(i => i.Medicine).SingleAsync(i => i.Medicine!.BrandName == "Adol");
        adol.Strength = "500MG";
        await _t.Db.SaveChangesAsync();

        var alternatives = await _t.Catalog().GetAlternativesAsync(await _t.MedicineIdAsync("Panadol"));

        Assert.Contains(alternatives, a => a.Medicine.BrandName == "Adol");
    }

    [Fact]
    public async Task Alternatives_OfAMedicineWithTwoIngredients_NeedBothToMatch()
    {
        var alternatives = await _t.Catalog().GetAlternativesAsync(await _t.MedicineIdAsync("Augmentin"));

        Assert.Empty(alternatives);
    }

    [Fact]
    public async Task Alternatives_OfAMissingMedicine_IsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _t.Catalog().GetAlternativesAsync(99999));
    }

    [Fact]
    public async Task Alternatives_CountOnlyAvailableListingsWithTwoPhotos()
    {
        await _t.AddUserAsync("donor", "Test Donor");
        await _t.AddListingAsync("donor", "Adol", images: 2);
        await _t.AddListingAsync("donor", "Adol", images: 2, status: Shefaa.Core.Enums.ListingStatus.Paused);
        await _t.AddListingAsync("donor", "Cetal", images: 1);

        var alternatives = await _t.Catalog().GetAlternativesAsync(await _t.MedicineIdAsync("Panadol"));

        Assert.Equal(1, alternatives.Single(a => a.Medicine.BrandName == "Adol").AvailableListings);
        Assert.Equal(0, alternatives.Single(a => a.Medicine.BrandName == "Cetal").AvailableListings);
    }

    [Fact]
    public async Task IsBanned_IsTrueWhenAnyIngredientIsOnTheBannedList()
    {
        var category = await _t.Db.Categories.FirstAsync();
        var tramadol = await _t.Db.ActiveIngredients.SingleAsync(i => i.Name == "Tramadol");
        var medicine = new Medicine
        {
            BrandName = "Test Banned",
            CategoryId = category.Id,
            Ingredients = [new MedicineIngredient { ActiveIngredientId = tramadol.Id, Strength = "50 mg" }],
        };
        _t.Db.Medicines.Add(medicine);
        await _t.Db.SaveChangesAsync();

        var catalog = _t.Catalog();

        Assert.True(await catalog.IsBannedAsync(medicine.Id));
        Assert.Equal(["Tramadol"], await catalog.GetBannedIngredientNamesAsync(medicine.Id));
        Assert.False(await catalog.IsBannedAsync(await _t.MedicineIdAsync("Panadol")));
    }

    [Fact]
    public async Task SeedingTwice_DoesNotDuplicateAnything()
    {
        var before = await _t.Db.Medicines.CountAsync();

        _t.SeedCatalog();

        Assert.Equal(before, await _t.Db.Medicines.CountAsync());
    }
}