using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Needs;
using Xunit;

namespace Shefaa.Tests.Integration;

public class NeedsIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public NeedsIntegrationTests()
    {
        _t.SeedCatalog();
        foreach (var id in new[] { "donor", "s1", "s2", "s3" })
        {
            _t.AddUserAsync(id, $"User {id}").GetAwaiter().GetResult();
        }
    }

    public void Dispose() => _t.Dispose();

    private async Task<CreateNeedRequest> NeedAsync(
        string brand = "Panadol", NeedUrgency urgency = NeedUrgency.Normal, string governorate = "Alexandria",
        double? lat = null, double? lng = null, int? radius = null)
        => new(await _t.MedicineIdAsync(brand), urgency, governorate, lat, lng, radius);

    [Fact]
    public async Task LocationWithoutRadius_UsesTheDefault25Km()
    {
        var need = await _t.Needs().CreateAsync("s1", await NeedAsync(lat: 31.2, lng: 29.9));

        Assert.Equal(25, need.RadiusKm);
        Assert.Equal(NeedStatus.Active, need.Status);
    }

    [Fact]
    public async Task WithoutALocation_ThereIsNoRadius()
    {
        var need = await _t.Needs().CreateAsync("s1", await NeedAsync(radius: 10));

        Assert.Null(need.RadiusKm);
        Assert.Null(need.Lat);
    }

    [Fact]
    public async Task UnknownMedicine_IsNotFound()
    {
        var request = new CreateNeedRequest(99999, NeedUrgency.Normal, "Alexandria", null, null, null);

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Needs().CreateAsync("s1", request));
    }

    [Fact]
    public async Task SecondActiveNeedForTheSameMedicine_IsAConflict_UntilTheFirstIsClosed()
    {
        var needs = _t.Needs();
        var first = await needs.CreateAsync("s1", await NeedAsync());

        await Assert.ThrowsAsync<ConflictException>(() => needs.CreateAsync("s1", NeedAsync().GetAwaiter().GetResult()));

        await needs.FulfillAsync("s1", first.Id);
        var again = await needs.CreateAsync("s1", await NeedAsync());
        Assert.Equal(NeedStatus.Active, again.Status);
    }

    [Fact]
    public async Task TheLimitOfActiveNeeds_IsEnforced()
    {
        var needs = _t.Needs(new NeedOptions { MaxActivePerSeeker = 2 });
        await needs.CreateAsync("s1", await NeedAsync("Panadol"));
        await needs.CreateAsync("s1", await NeedAsync("Brufen"));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(async () => await needs.CreateAsync("s1", await NeedAsync("Cataflam")));
        Assert.Contains("at most 2", error.Message);
    }

    [Fact]
    public async Task OnlyTheOwner_CanCloseANeed_AndOnlyOnce()
    {
        var needs = _t.Needs();
        var need = await needs.CreateAsync("s1", await NeedAsync());

        await Assert.ThrowsAsync<NotFoundException>(() => needs.FulfillAsync("s2", need.Id));
        await needs.FulfillAsync("s1", need.Id);
        await Assert.ThrowsAsync<ConflictException>(() => needs.FulfillAsync("s1", need.Id));
    }

    [Fact]
    public async Task Board_ShowsTheMostUrgentFirst()
    {
        var needs = _t.Needs();
        await needs.CreateAsync("s1", await NeedAsync("Panadol", NeedUrgency.Normal));
        await needs.CreateAsync("s2", await NeedAsync("Brufen", NeedUrgency.Critical));
        await needs.CreateAsync("s3", await NeedAsync("Cataflam", NeedUrgency.Urgent));

        var board = await needs.ListActiveAsync(null, null, null, 1, 20);

        Assert.Equal(["Brufen", "Cataflam", "Panadol"], board.Select(n => n.MedicineName));
    }

    [Fact]
    public async Task Board_FiltersByUrgencyGovernorateAndMedicine_AndHidesClosedNeeds()
    {
        var needs = _t.Needs();
        var panadol = await needs.CreateAsync("s1", await NeedAsync("Panadol", NeedUrgency.Urgent, "Alexandria"));
        await needs.CreateAsync("s2", await NeedAsync("Brufen", NeedUrgency.Critical, "Cairo"));

        Assert.Equal(["Brufen"], (await needs.ListActiveAsync(null, null, NeedUrgency.Critical, 1, 20)).Select(n => n.MedicineName));
        Assert.Equal(["Brufen"], (await needs.ListActiveAsync(null, "Cairo", null, 1, 20)).Select(n => n.MedicineName));
        Assert.Equal(["Panadol"], (await needs.ListActiveAsync(panadol.MedicineId, null, null, 1, 20)).Select(n => n.MedicineName));

        await needs.FulfillAsync("s1", panadol.Id);
        Assert.Equal(["Brufen"], (await needs.ListActiveAsync(null, null, null, 1, 20)).Select(n => n.MedicineName));
    }

    [Fact]
    public async Task Board_NeverShowsWhoAskedOrWhereExactly()
    {
        var names = typeof(PublicNeedDto).GetProperties().Select(p => p.Name).ToList();

        Assert.DoesNotContain(names, n => n.Contains("Seeker") || n.Contains("Lat") || n.Contains("Lng") || n.Contains("User"));
        Assert.Contains("Governorate", names);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task MatchesForAListing_AreTheNeedsForThatMedicineInsideTheirRadius()
    {
        var needs = _t.Needs();
        await needs.CreateAsync("s1", await NeedAsync("Panadol", NeedUrgency.Urgent, lat: 31.21, lng: 29.91, radius: 25));
        await needs.CreateAsync("s2", await NeedAsync("Panadol", NeedUrgency.Normal, "Cairo", lat: 30.0444, lng: 31.2357, radius: 25));
        await needs.CreateAsync("s3", await NeedAsync("Panadol", NeedUrgency.Normal));
        await needs.CreateAsync("s1", await NeedAsync("Brufen", NeedUrgency.Critical));
        var listing = await _t.AddListingAsync("donor", "Panadol");

        var matches = await needs.FindMatchesForListingAsync(listing.Id);

        // s1 is close and urgent, s3 has no location (anywhere), s2 is about 180 km away, Brufen is another medicine.
        Assert.Equal(["s1", "s3"], matches.Select(m => m.SeekerId));
        Assert.Equal(NeedUrgency.Urgent, matches[0].Urgency);
    }

    [Fact]
    public async Task MatchesForAListing_SkipClosedNeeds_AndAnUnknownListingIsNotFound()
    {
        var needs = _t.Needs();
        var need = await needs.CreateAsync("s3", await NeedAsync("Panadol"));
        var listing = await _t.AddListingAsync("donor", "Panadol");
        await needs.FulfillAsync("s3", need.Id);

        Assert.Empty(await needs.FindMatchesForListingAsync(listing.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => needs.FindMatchesForListingAsync(99999));
    }
}