using Xunit;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Tests.Integration;

/// <summary>BE3-02, BE3-08, BE3-10: notifications, background jobs and the shortage heatmap.</summary>
public class JobsAndHeatmapIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public JobsAndHeatmapIntegrationTests()
    {
        _t.SeedCatalog();
        _t.AddUserAsync("donor", "Donor").GetAwaiter().GetResult();
        _t.AddUserAsync("seeker", "Seeker").GetAwaiter().GetResult();
    }

    private DateOnly Today => DateOnly.FromDateTime(_t.Clock.GetUtcNow().UtcDateTime);

    // ---- Notifications (BE3-02) ----

    [Fact]
    public async Task Notifications_UnreadCount_MarkRead_AndOwnership()
    {
        var service = _t.Notifications();
        var first = await service.NotifyAsync(new NotificationMessage("seeker", NotificationType.General, "Hi", "One"));
        await service.NotifyAsync(new NotificationMessage("seeker", NotificationType.General, "Hi", "Two"));

        Assert.Equal(2, await service.UnreadCountAsync("seeker"));
        await Assert.ThrowsAsync<NotFoundException>(() => service.MarkReadAsync("donor", first.Id));

        await service.MarkReadAsync("seeker", first.Id);
        Assert.Equal(1, await service.UnreadCountAsync("seeker"));
        Assert.Single(await service.ListAsync("seeker", unreadOnly: true, 1, 20));
        Assert.Equal(1, await service.MarkAllReadAsync("seeker"));
        Assert.Equal(2, _t.Sent.Count);
    }

    // ---- Background jobs (BE3-08) ----

    [Fact]
    public async Task ExpiryReminders_FireOnReminderDaysOnly()
    {
        var soon = await _t.AddListingAsync("donor");
        soon.ExpiryDate = Today.AddDays(14);
        var later = await _t.AddListingAsync("donor");
        later.ExpiryDate = Today.AddDays(20);
        await _t.Db.SaveChangesAsync();

        Assert.Equal(1, await _t.Jobs().SendExpiryRemindersAsync());
        Assert.Equal(NotificationType.ListingExpiring, Assert.Single(_t.Sent).Type);
    }

    [Fact]
    public async Task ArchiveExpired_MovesListingToExpired()
    {
        var listing = await _t.AddListingAsync("donor");
        listing.ExpiryDate = Today.AddDays(-1);
        await _t.Db.SaveChangesAsync();

        Assert.Equal(1, await _t.Jobs().ArchiveExpiredAsync());
        _t.Fresh();
        Assert.Equal(ListingStatus.Expired, (await _t.Db.DonationListings.FindAsync(listing.Id))!.Status);
    }

    [Fact]
    public async Task StaleReservation_IsReleased_FreshOneIsKept()
    {
        var stale = await _t.AddListingAsync("donor", status: ListingStatus.Reserved);
        stale.ReservedAt = _t.Clock.GetUtcNow().UtcDateTime.AddHours(-49);
        var fresh = await _t.AddListingAsync("donor", status: ListingStatus.Reserved);
        fresh.ReservedAt = _t.Clock.GetUtcNow().UtcDateTime.AddHours(-1);
        await _t.Db.SaveChangesAsync();

        Assert.Equal(1, await _t.Jobs().ReleaseStaleReservationsAsync());
        _t.Fresh();
        Assert.Equal(ListingStatus.Available, (await _t.Db.DonationListings.FindAsync(stale.Id))!.Status);
        Assert.Equal(ListingStatus.Reserved, (await _t.Db.DonationListings.FindAsync(fresh.Id))!.Status);
    }

    [Fact]
    public async Task NewListing_AlertsSeekersWhoNeedIt()
    {
        var medicineId = await _t.MedicineIdAsync("Panadol");
        await _t.Needs().CreateAsync("seeker", new CreateNeedRequest(medicineId, NeedUrgency.Critical, "Alexandria", 31.2, 29.9, 10));
        var listing = await _t.AddListingAsync("donor");

        Assert.Equal(1, await _t.Jobs().NotifyMatchingNeedsAsync(listing.Id));
        var alert = Assert.Single(_t.Sent);
        Assert.Equal(("seeker", NotificationType.MedicineAvailable, true), (alert.UserId, alert.Type, alert.Urgent));
    }

    // ---- Shortage heatmap (BE3-10) ----

    private int _seekers;

    // One active need per seeker and medicine is allowed, so every need gets its own seeker.
    private async Task AddNeedAsync(string governorate, NeedUrgency urgency, string brand = "Panadol")
    {
        var seekerId = $"heat-seeker-{++_seekers}";
        await _t.AddUserAsync(seekerId, seekerId);
        _t.Db.MedicineNeeds.Add(new MedicineNeed
        {
            SeekerId = seekerId,
            MedicineId = await _t.MedicineIdAsync(brand),
            Urgency = urgency,
            Governorate = governorate,
            CreatedAt = _t.Clock.GetUtcNow().UtcDateTime,
        });
        await _t.Db.SaveChangesAsync();
    }

    [Fact]
    public async Task Heatmap_WeighsDemand_SubtractsSupply_AndMergesSpellings()
    {
        await AddNeedAsync("Cairo", NeedUrgency.Critical);
        await AddNeedAsync(" cairo", NeedUrgency.Urgent);
        await AddNeedAsync("Alexandria", NeedUrgency.Normal);
        await AddNeedAsync("Alexandria", NeedUrgency.Normal);
        await _t.AddListingAsync("donor");       // Alexandria supply
        _t.Db.BloodRequests.Add(new BloodRequest
        {
            RequesterId = "seeker", BloodType = "O-", Units = 1, HospitalName = "H", Governorate = "Giza",
            LocationLat = 30.0, LocationLng = 31.2, RadiusKm = 25, Urgency = NeedUrgency.Urgent,
            CreatedAt = _t.Clock.GetUtcNow().UtcDateTime,
        });
        await _t.Db.SaveChangesAsync();

        var map = await _t.Shortages().GetHeatmapAsync(null);

        Assert.Equal(["Cairo", "Giza", "Alexandria"], map.Governorates.Select(g => g.Governorate));
        var cairo = map.Governorates[0];
        Assert.Equal((1, 1, 5, 1.0), (cairo.CriticalNeeds, cairo.UrgentNeeds, cairo.Demand, cairo.Intensity));
        var alexandria = map.Governorates[2];
        Assert.Equal((2, 1, 0.2), (alexandria.Demand, alexandria.AvailableListings, alexandria.Intensity));
        Assert.Equal(["Panadol"], cairo.TopMedicines);
    }

    [Fact]
    public async Task Heatmap_ForOneMedicine_LeavesOutOthersAndBlood()
    {
        await AddNeedAsync("Cairo", NeedUrgency.Normal, "Panadol");
        var other = _t.Db.Medicines.First(m => m.BrandName != "Panadol").BrandName;
        await AddNeedAsync("Giza", NeedUrgency.Normal, other);

        var map = await _t.Shortages().GetHeatmapAsync(await _t.MedicineIdAsync("Panadol"));

        Assert.Equal("Cairo", Assert.Single(map.Governorates).Governorate);
    }

    public void Dispose() => _t.Dispose();
}
