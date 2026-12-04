using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings;
using Xunit;

namespace Shefaa.Tests.Integration;

public class RequestFlowIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public RequestFlowIntegrationTests()
    {
        _t.SeedCatalog();
        _t.AddUserAsync("donor", "Test Donor").GetAwaiter().GetResult();
        _t.AddUserAsync("seeker1", "Seeker One").GetAwaiter().GetResult();
        _t.AddUserAsync("seeker2", "Seeker Two").GetAwaiter().GetResult();
    }

    public void Dispose() => _t.Dispose();

    private static CreateRequestInput Input(int quantity = 1) => new(quantity, "please", null);

    private void PassTheCooldown() => _t.Clock.Advance(TimeSpan.FromMinutes(6));

    private async Task<ListingStatus> StatusOfAsync(int listingId)
    {
        _t.Fresh();
        return (await _t.Db.DonationListings.SingleAsync(l => l.Id == listingId)).Status;
    }

    [Fact]
    public async Task FirstRequest_MovesTheListingToRequested()
    {
        var listing = await _t.AddListingAsync("donor");

        var request = await _t.Requests().CreateAsync("seeker1", listing.Id, Input());

        Assert.Equal(RequestStatus.Pending, request.Status);
        Assert.Equal(ListingStatus.Requested, await StatusOfAsync(listing.Id));
    }

    [Fact]
    public async Task DonorCannotRequestTheirOwnListing()
    {
        var listing = await _t.AddListingAsync("donor");

        await Assert.ThrowsAsync<ForbiddenException>(() => _t.Requests().CreateAsync("donor", listing.Id, Input()));
    }

    [Fact]
    public async Task QuantityAboveTheListing_IsRejected()
    {
        var listing = await _t.AddListingAsync("donor", quantity: 2);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Requests().CreateAsync("seeker1", listing.Id, Input(3)));
    }

    [Fact]
    public async Task ListingThatIsNotAvailable_LooksMissing()
    {
        var listing = await _t.AddListingAsync("donor", status: ListingStatus.Paused);

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Requests().CreateAsync("seeker1", listing.Id, Input()));
    }

    [Fact]
    public async Task SecondPendingRequestForTheSameListing_IsAConflict()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        await requests.CreateAsync("seeker1", listing.Id, Input());
        PassTheCooldown();

        await Assert.ThrowsAsync<ConflictException>(() => requests.CreateAsync("seeker1", listing.Id, Input()));
    }

    [Fact]
    public async Task PrescriptionOnlyMedicine_NeedsAPrescriptionPhoto()
    {
        var listing = await _t.AddListingAsync("donor", "Augmentin");

        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Requests().CreateAsync("seeker1", listing.Id, Input()));
    }

    [Fact]
    public async Task PrescriptionPhoto_IsSavedPrivately()
    {
        var storage = Substitute.For<IFileStorage>();
        storage.SavePrivateAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns("key123.png");
        var listing = await _t.AddListingAsync("donor", "Augmentin");

        var request = await _t.Requests(storage: storage).CreateAsync(
            "seeker1", listing.Id, Input(), new ImageUpload(new MemoryStream([1, 2, 3]), "image/png", 3));

        Assert.True(request.HasPrescription);
        await storage.Received(1).SavePrivateAsync(Arg.Any<Stream>(), ".png", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PrescriptionPhoto_CanBeOpenedOnlyByTheSeekerAndTheDonor()
    {
        var storage = Substitute.For<IFileStorage>();
        storage.SavePrivateAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns("key123.png");
        storage.OpenPrivateReadAsync("key123.png", Arg.Any<CancellationToken>()).Returns(_ => Task.FromResult<Stream?>(new MemoryStream([1])));
        var listing = await _t.AddListingAsync("donor", "Augmentin");
        var requests = _t.Requests(storage: storage);
        var request = await requests.CreateAsync("seeker1", listing.Id, Input(), new ImageUpload(new MemoryStream([1]), "image/png", 1));

        Assert.NotNull(await requests.GetPrescriptionAsync("seeker1", request.Id));
        Assert.NotNull(await requests.GetPrescriptionAsync("donor", request.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => requests.GetPrescriptionAsync("seeker2", request.Id));
    }

    [Fact]
    public async Task Cooldown_BlocksAnotherRequestUntilItPasses()
    {
        var first = await _t.AddListingAsync("donor", "Panadol");
        var second = await _t.AddListingAsync("donor", "Brufen");
        var requests = _t.Requests();
        await requests.CreateAsync("seeker1", first.Id, Input());

        var tooSoon = await Assert.ThrowsAsync<BusinessRuleException>(() => requests.CreateAsync("seeker1", second.Id, Input()));
        Assert.Contains("wait", tooSoon.Message);

        PassTheCooldown();
        var request = await requests.CreateAsync("seeker1", second.Id, Input());
        Assert.Equal(RequestStatus.Pending, request.Status);
    }

    [Fact]
    public async Task FourthPendingRequest_IsRejected()
    {
        var requests = _t.Requests();
        foreach (var brand in new[] { "Panadol", "Brufen", "Cataflam" })
        {
            var listing = await _t.AddListingAsync("donor", brand);
            await requests.CreateAsync("seeker1", listing.Id, Input());
            PassTheCooldown();
        }

        var fourth = await _t.AddListingAsync("donor", "Adol");

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => requests.CreateAsync("seeker1", fourth.Id, Input()));
        Assert.Contains("at most 3", error.Message);
    }

    [Fact]
    public async Task Accept_ReservesTheListingDeclinesTheOthersAndOpensTheChat()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var first = await requests.CreateAsync("seeker1", listing.Id, Input());
        PassTheCooldown();
        var second = await requests.CreateAsync("seeker2", listing.Id, Input());

        var accepted = await requests.AcceptAsync("donor", first.Id);

        Assert.Equal(1, accepted.DeclinedOthers);
        _t.Fresh();
        var saved = await _t.Db.DonationListings.SingleAsync(l => l.Id == listing.Id);
        Assert.Equal(ListingStatus.Reserved, saved.Status);
        Assert.NotNull(saved.ReservedAt);
        Assert.Matches(@"^\d{4}$", saved.HandoverCode);
        Assert.Equal(RequestStatus.Accepted, (await _t.Db.DonationRequests.SingleAsync(r => r.Id == first.Id)).Status);
        Assert.Equal(RequestStatus.Declined, (await _t.Db.DonationRequests.SingleAsync(r => r.Id == second.Id)).Status);
        var thread = await _t.Db.ChatThreads.SingleAsync();
        Assert.Equal(first.Id, thread.DonationRequestId);
        Assert.Equal(thread.Id, accepted.ChatThreadId);
    }

    [Fact]
    public async Task Accept_ByAnotherUser_LooksLikeAMissingRequest()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker1", listing.Id, Input());

        await Assert.ThrowsAsync<NotFoundException>(() => requests.AcceptAsync("seeker2", request.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => requests.AcceptAsync("seeker1", request.Id));
    }

    [Fact]
    public async Task Accept_Twice_IsAConflict()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker1", listing.Id, Input());
        await requests.AcceptAsync("donor", request.Id);

        await Assert.ThrowsAsync<ConflictException>(() => requests.AcceptAsync("donor", request.Id));
    }

    [Fact]
    public async Task Decline_TheLastPendingRequest_ReturnsTheListingToAvailable()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker1", listing.Id, Input());

        await requests.DeclineAsync("donor", request.Id);

        Assert.Equal(ListingStatus.Available, await StatusOfAsync(listing.Id));
    }

    [Fact]
    public async Task Decline_WhileAnotherRequestIsPending_KeepsTheListingRequested()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var first = await requests.CreateAsync("seeker1", listing.Id, Input());
        PassTheCooldown();
        await requests.CreateAsync("seeker2", listing.Id, Input());

        await requests.DeclineAsync("donor", first.Id);

        Assert.Equal(ListingStatus.Requested, await StatusOfAsync(listing.Id));
    }

    [Fact]
    public async Task Withdraw_TheLastPendingRequest_ReturnsTheListingToAvailable()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker1", listing.Id, Input());

        await requests.WithdrawAsync("seeker1", request.Id);

        Assert.Equal(ListingStatus.Available, await StatusOfAsync(listing.Id));
        await Assert.ThrowsAsync<ConflictException>(() => requests.WithdrawAsync("seeker1", request.Id));
    }

    [Fact]
    public async Task Handover_ForAnAcceptedRequest_ShowsTheDonorsAddressOnPickup_AndTheCodeOnlyToTheSeeker()
    {
        var listing = await _t.AddListingAsync("donor", handover: HandoverMethod.Pickup);
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker1", listing.Id, Input());
        await requests.AcceptAsync("donor", request.Id);

        var forSeeker = await requests.GetHandoverAsync("seeker1", request.Id);
        var forDonor = await requests.GetHandoverAsync("donor", request.Id);

        Assert.Equal("12 Test Street", forSeeker.Location?.Description);
        Assert.NotNull(forSeeker.Code);
        Assert.Null(forDonor.Code);
        await Assert.ThrowsAsync<NotFoundException>(() => requests.GetHandoverAsync("seeker2", request.Id));
    }

    [Fact]
    public async Task Handover_BeforeAcceptance_IsAConflict()
    {
        var listing = await _t.AddListingAsync("donor");
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker1", listing.Id, Input());

        await Assert.ThrowsAsync<ConflictException>(() => requests.GetHandoverAsync("seeker1", request.Id));
    }

    [Fact]
    public async Task TwoPendingRequestsFromTheSameSeekerOnOneListing_AreRejectedByTheDatabase()
    {
        var listing = await _t.AddListingAsync("donor");
        _t.Db.DonationRequests.Add(new DonationRequest { ListingId = listing.Id, SeekerId = "seeker1", Quantity = 1, CreatedAt = DateTime.UtcNow });
        await _t.Db.SaveChangesAsync();

        _t.Db.DonationRequests.Add(new DonationRequest { ListingId = listing.Id, SeekerId = "seeker1", Quantity = 1, CreatedAt = DateTime.UtcNow });

        await Assert.ThrowsAsync<DbUpdateException>(() => _t.Db.SaveChangesAsync());
    }
}