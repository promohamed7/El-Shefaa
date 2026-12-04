using Xunit;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Tests.Integration;

/// <summary>BE3-06: donor registration, compatible donors within the radius, responses.</summary>
public class BloodIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public BloodIntegrationTests()
    {
        foreach (var id in new[] { "requester", "near-o", "near-a", "far-o", "recent-o" })
        {
            _t.AddUserAsync(id, id).GetAwaiter().GetResult();
        }
    }

    // Alexandria centre and a point about 150 km away (Cairo).
    private const double Lat = 31.20, Lng = 29.92, FarLat = 30.04, FarLng = 31.24;

    private async Task RegisterAsync(string id, string type, double lat, double lng, DateOnly? lastDonation = null) =>
        await _t.Blood().RegisterDonorAsync(id, new RegisterDonorRequest(type, "Alexandria", lat, lng, true, lastDonation));

    private static CreateBloodRequest Request(string type = "A+", NeedUrgency urgency = NeedUrgency.Urgent) =>
        new(type, 2, "Alexandria University Hospital", "Alexandria", Lat, Lng, null, urgency, null);

    [Fact]
    public async Task CreateRequest_AlertsOnlyCompatibleAvailableDonorsInRadius()
    {
        await RegisterAsync("near-o", "O-", Lat + 0.01, Lng);
        await RegisterAsync("near-a", "B+", Lat, Lng + 0.01);          // cannot give to A+
        await RegisterAsync("far-o", "O+", FarLat, FarLng);           // outside 25 km
        await RegisterAsync("recent-o", "O+", Lat, Lng, DateOnly.FromDateTime(_t.Clock.GetUtcNow().UtcDateTime.AddDays(-10)));

        var created = await _t.Blood().CreateRequestAsync("requester", Request());

        Assert.Equal(1, created.AlertedDonors);
        var alert = Assert.Single(_t.Sent);
        Assert.Equal("near-o", alert.UserId);
        Assert.Equal(NotificationType.BloodRequestNearby, alert.Type);
    }

    [Fact]
    public async Task CriticalRequest_IsUrgentNotification()
    {
        await RegisterAsync("near-o", "O-", Lat, Lng);

        await _t.Blood().CreateRequestAsync("requester", Request(urgency: NeedUrgency.Critical));

        Assert.True(Assert.Single(_t.Sent).Urgent);
    }

    [Fact]
    public async Task Respond_NotifiesRequester_AndListsResponder()
    {
        await RegisterAsync("near-o", "O-", Lat, Lng);
        var created = await _t.Blood().CreateRequestAsync("requester", Request());

        var nearby = await _t.Blood().ListNearbyAsync("near-o");
        Assert.Equal(created.Id, Assert.Single(nearby).Id);

        await _t.Blood().RespondAsync("near-o", created.Id, "On my way");
        await Assert.ThrowsAsync<ConflictException>(() => _t.Blood().RespondAsync("near-o", created.Id, "Again"));

        Assert.Contains(_t.Sent, m => m.UserId == "requester" && m.Type == NotificationType.BloodResponseReceived);
        var responder = Assert.Single(await _t.Blood().ListRespondersAsync("requester", created.Id));
        Assert.Equal("On my way", responder.Message);
        await Assert.ThrowsAsync<NotFoundException>(() => _t.Blood().ListRespondersAsync("near-o", created.Id));
    }

    [Fact]
    public async Task InvalidBloodType_IsRejected()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => RegisterAsync("near-o", "C+", Lat, Lng));
    }

    public void Dispose() => _t.Dispose();
}
