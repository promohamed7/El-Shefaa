using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings;
using Shefaa.Services.Listings.Safety;
using Xunit;

namespace Shefaa.Tests.Integration;

internal static class ListingServiceFactory
{
    /// <summary>The real listing service with the real safety rules.</summary>
    public static ListingService Listings(this TestDb t)
    {
        var safety = new ListingSafetyService([
            new ExpiryRule(new SafetyOptions(), t.Clock),
            new BannedSubstanceRule(t.Catalog()),
            new ColdChainRule(t.Uow),
            new PartnerRule(t.Uow),
        ]);
        return new ListingService(t.Uow, Substitute.For<IFileStorage>(), safety);
    }
}

public class ListingIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public ListingIntegrationTests()
    {
        _t.SeedCatalog();
        _t.AddUserAsync("donor", "Test Donor").GetAwaiter().GetResult();
        _t.AddUserAsync("other", "Other").GetAwaiter().GetResult();
        _t.AddUserAsync("pharm", "Pharmacy User").GetAwaiter().GetResult();
    }

    public void Dispose() => _t.Dispose();

    private async Task<CreateListingRequest> NewAsync(
        string brand = "Panadol", DateOnly? expiry = null, HandoverMethod handover = HandoverMethod.InPerson, int? partnerId = null)
        => new(ListingType.Medicine, await _t.MedicineIdAsync(brand), null, 1, expiry ?? new DateOnly(2027, 12, 31),
            "Sealed", "12 Test Street", 31.2, 29.9, "Smouha", "Alexandria", handover, partnerId);

    private static UpdateListingRequest Update(DateOnly? expiry = null) =>
        new(2, expiry ?? new DateOnly(2027, 12, 31), "Sealed", "12 Test Street", 31.2, 29.9, "Smouha", "Alexandria", HandoverMethod.InPerson, null);

    private static SearchListingsRequest Search(
        string? query = null, double? lat = null, double? lng = null, double? radius = null,
        ListingSort sort = ListingSort.Newest, int page = 1, int pageSize = 20)
        => new(query, null, null, lat, lng, radius, sort, page, pageSize);

    private async Task<int> BannedMedicineAsync()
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
        return medicine.Id;
    }

    // ---- creating, with the safety rules ----

    [Fact]
    public async Task ANewMedicineListing_StartsAvailable()
    {
        var listing = await _t.Listings().CreateAsync("donor", await NewAsync());

        Assert.Equal(ListingStatus.Available, listing.Status);
        Assert.Equal("Panadol", listing.ItemName);
        Assert.Equal("12 Test Street", listing.Location);
    }

    [Fact]
    public async Task ExpiryTooClose_IsRejected()
    {
        var request = await NewAsync(expiry: new DateOnly(2026, 12, 20));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Listings().CreateAsync("donor", request));
        Assert.Contains("60", error.Message);
    }

    [Fact]
    public async Task ABannedSubstance_IsRejected()
    {
        var banned = await BannedMedicineAsync();
        var request = (await NewAsync()) with { MedicineId = banned };

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Listings().CreateAsync("donor", request));
        Assert.Contains("Tramadol", error.Message);
    }

    [Fact]
    public async Task ColdChainMedicine_NeedsAPartnerPharmacy()
    {
        var request = await NewAsync("Lantus");

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Listings().CreateAsync("donor", request));
        Assert.Contains("Cold-chain", error.Message);
    }

    [Fact]
    public async Task ColdChainMedicine_ThroughAVerifiedPharmacy_IsAccepted()
    {
        var pharmacy = await _t.AddPharmacyAsync("pharm");
        var request = await NewAsync("Lantus", handover: HandoverMethod.PartnerPharmacy, partnerId: pharmacy.Id);

        var listing = await _t.Listings().CreateAsync("donor", request);

        Assert.Equal(ListingStatus.Available, listing.Status);
    }

    [Fact]
    public async Task PartnerHandover_WithAnUnknownPartner_IsRejected()
    {
        var request = await NewAsync(handover: HandoverMethod.PartnerPharmacy, partnerId: 9999);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Listings().CreateAsync("donor", request));
    }

    [Fact]
    public async Task SeveralProblems_AreReportedTogether()
    {
        var request = await NewAsync("Lantus", expiry: new DateOnly(2026, 12, 20));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Listings().CreateAsync("donor", request));

        Assert.Contains("60", error.Message);
        Assert.Contains("Cold-chain", error.Message);
    }

    [Fact]
    public async Task UnknownMedicine_IsNotFound()
    {
        var request = (await NewAsync()) with { MedicineId = 99999 };

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Listings().CreateAsync("donor", request));
    }

    // ---- editing, pausing, cancelling ----

    [Fact]
    public async Task Update_ChangesTheDetails_AndRunsTheSafetyRulesAgain()
    {
        var listings = _t.Listings();
        var created = await listings.CreateAsync("donor", await NewAsync());

        var updated = await listings.UpdateAsync("donor", created.Id, Update());
        Assert.Equal(2, updated.Quantity);

        await Assert.ThrowsAsync<BusinessRuleException>(() => listings.UpdateAsync("donor", created.Id, Update(new DateOnly(2026, 12, 20))));
    }

    [Fact]
    public async Task OnlyTheOwner_CanSeeOrChangeAListing()
    {
        var listings = _t.Listings();
        var created = await listings.CreateAsync("donor", await NewAsync());

        await Assert.ThrowsAsync<NotFoundException>(() => listings.GetMineAsync("other", created.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => listings.UpdateAsync("other", created.Id, Update()));
        await Assert.ThrowsAsync<NotFoundException>(() => listings.CancelAsync("other", created.Id));
    }

    [Fact]
    public async Task ARequestedListing_CannotBeEdited()
    {
        var listing = await _t.AddListingAsync("donor", status: ListingStatus.Requested);

        await Assert.ThrowsAsync<ConflictException>(() => _t.Listings().UpdateAsync("donor", listing.Id, Update()));
    }

    [Fact]
    public async Task PauseAndResume_MoveBetweenAvailableAndPaused()
    {
        var listings = _t.Listings();
        var created = await listings.CreateAsync("donor", await NewAsync());

        Assert.Equal(ListingStatus.Paused, (await listings.PauseAsync("donor", created.Id)).Status);
        await Assert.ThrowsAsync<ConflictException>(() => listings.PauseAsync("donor", created.Id));
        Assert.Equal(ListingStatus.Available, (await listings.ResumeAsync("donor", created.Id)).Status);
        await Assert.ThrowsAsync<ConflictException>(() => listings.ResumeAsync("donor", created.Id));
    }

    [Fact]
    public async Task Resume_RunsTheSafetyRulesAgain()
    {
        var listings = _t.Listings();
        var created = await listings.CreateAsync("donor", await NewAsync());
        await listings.PauseAsync("donor", created.Id);

        _t.Clock.Advance(TimeSpan.FromDays(400));

        await Assert.ThrowsAsync<BusinessRuleException>(() => listings.ResumeAsync("donor", created.Id));
    }

    [Fact]
    public async Task Cancel_KeepsTheRowForHistory_AndCannotRepeat()
    {
        var listings = _t.Listings();
        var created = await listings.CreateAsync("donor", await NewAsync());

        await listings.CancelAsync("donor", created.Id);

        Assert.Equal(ListingStatus.Cancelled, (await listings.GetMineAsync("donor", created.Id)).Status);
        await Assert.ThrowsAsync<ConflictException>(() => listings.CancelAsync("donor", created.Id));
        Assert.Single(await listings.ListMineAsync("donor", ListingStatus.Cancelled));
    }

    [Fact]
    public async Task Impact_CountsCompletedActiveAndTotal()
    {
        await _t.AddListingAsync("donor", status: ListingStatus.Completed);
        await _t.AddListingAsync("donor", status: ListingStatus.Available);
        await _t.AddListingAsync("donor", status: ListingStatus.Cancelled);

        var impact = await _t.Listings().GetImpactAsync("donor");

        Assert.Equal(new DonorImpactDto(1, 1, 3), impact);
    }

    // ---- what other users see ----

    [Fact]
    public async Task PublicView_HidesTheExactAddress_AndGivesTheDistance()
    {
        var listing = await _t.AddListingAsync("donor");

        var view = await _t.Listings().GetPublicAsync(listing.Id, 31.2, 29.9);

        var names = typeof(PublicListingDto).GetProperties().Select(p => p.Name).ToList();
        Assert.DoesNotContain("Location", names);
        Assert.DoesNotContain("LocationLat", names);
        Assert.DoesNotContain("DonorId", names);
        Assert.Equal("Smouha", view.District);
        Assert.Equal(0.0, view.DistanceKm);
    }

    [Fact]
    public async Task PublicView_OfAListingThatIsNotAvailable_IsNotFound()
    {
        var listing = await _t.AddListingAsync("donor", status: ListingStatus.Paused);

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Listings().GetPublicAsync(listing.Id, null, null));
    }

    // ---- search ----

    [Fact]
    public async Task Search_ShowsOnlyAvailableListings_AndMedicineNeedsTwoPhotos()
    {
        await _t.AddListingAsync("donor", "Panadol", images: 2);
        await _t.AddListingAsync("donor", "Brufen", images: 1);
        await _t.AddListingAsync("donor", "Cataflam", images: 2, status: ListingStatus.Paused);

        var found = await _t.Listings().SearchAsync(Search());

        Assert.Equal(["Panadol"], found.Select(l => l.ItemName));
    }

    [Fact]
    public async Task Search_FindsByIngredient()
    {
        await _t.AddListingAsync("donor", "Panadol");
        await _t.AddListingAsync("donor", "Brufen");

        // SQLite compares text case-sensitively; SQL Server (default collation) does not, so the capital I keeps this test about the query.
        var found = await _t.Listings().SearchAsync(Search("Ibuprofen"));

        Assert.Equal(["Brufen"], found.Select(l => l.ItemName));
    }

    [Fact]
    public async Task Search_GivesTheArea_NotTheExactPoint()
    {
        var listing = await _t.AddListingAsync("donor", "Panadol");
        listing.LocationLat = 31.21567;
        listing.LocationLng = 29.94421;
        await _t.Db.SaveChangesAsync();

        var found = Assert.Single(await _t.Listings().SearchAsync(Search()));
        var one = await _t.Listings().GetPublicAsync(listing.Id, null, null);

        Assert.Equal((31.22, 29.94), (found.AreaLat, found.AreaLng));
        Assert.Equal((31.22, 29.94), (one.AreaLat, one.AreaLng));
    }

    [Fact]
    public async Task Search_SortsByDistance_AndFiltersByRadius()
    {
        await _t.AddListingAsync("donor", "Panadol");
        var cairo = await _t.AddListingAsync("donor", "Brufen");
        cairo.LocationLat = 30.0444;
        cairo.LocationLng = 31.2357;
        await _t.Db.SaveChangesAsync();
        var listings = _t.Listings();

        var nearest = await listings.SearchAsync(Search(lat: 31.2, lng: 29.9, sort: ListingSort.Nearest));
        Assert.Equal(["Panadol", "Brufen"], nearest.Select(l => l.ItemName));
        Assert.Equal(0.0, nearest[0].DistanceKm);
        Assert.InRange(nearest[1].DistanceKm!.Value, 178, 184);

        var within = await listings.SearchAsync(Search(lat: 31.2, lng: 29.9, radius: 10));
        Assert.Equal(["Panadol"], within.Select(l => l.ItemName));
    }

    [Fact]
    public async Task Search_SortsByExpiryDate()
    {
        await _t.AddListingAsync("donor", "Panadol");
        var sooner = await _t.AddListingAsync("donor", "Brufen");
        sooner.ExpiryDate = new DateOnly(2027, 3, 1);
        await _t.Db.SaveChangesAsync();

        var found = await _t.Listings().SearchAsync(Search(sort: ListingSort.ExpirySoonest));

        Assert.Equal(["Brufen", "Panadol"], found.Select(l => l.ItemName));
    }

    [Fact]
    public async Task Search_IsPaged()
    {
        foreach (var brand in new[] { "Panadol", "Brufen", "Cataflam" })
        {
            await _t.AddListingAsync("donor", brand);
        }

        var listings = _t.Listings();

        Assert.Equal(2, (await listings.SearchAsync(Search(pageSize: 2, page: 1))).Count);
        Assert.Single(await listings.SearchAsync(Search(pageSize: 2, page: 2)));
    }

    [Fact]
    public async Task Search_InvalidPositionOptions_AreRejected()
    {
        var listings = _t.Listings();

        await Assert.ThrowsAsync<BusinessRuleException>(() => listings.SearchAsync(Search(sort: ListingSort.Nearest)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => listings.SearchAsync(Search(lat: 31.2)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => listings.SearchAsync(Search(radius: 10)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => listings.SearchAsync(Search(lat: 95, lng: 29.9)));
    }
}