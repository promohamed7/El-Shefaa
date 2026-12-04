using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Xunit;

namespace Shefaa.Tests.Integration;

public class HandoverIntegrationTests : IDisposable
{
    private readonly TestDb _t = new();

    public HandoverIntegrationTests()
    {
        _t.SeedCatalog();
        _t.AddUserAsync("donor", "Test Donor").GetAwaiter().GetResult();
        _t.AddUserAsync("seeker", "Test Seeker").GetAwaiter().GetResult();
        _t.AddUserAsync("stranger", "Stranger").GetAwaiter().GetResult();
        _t.AddUserAsync("pharm", "Pharmacy User").GetAwaiter().GetResult();
    }

    public void Dispose() => _t.Dispose();

    private static string WrongCode(string code) => code == "0000" ? "1111" : "0000";

    private async Task<(int ListingId, int RequestId, string Code)> AcceptedAsync(
        HandoverMethod method = HandoverMethod.Pickup, int? partnerId = null)
    {
        var listing = await _t.AddListingAsync("donor", handover: method, partnerId: partnerId);
        var requests = _t.Requests();
        var request = await requests.CreateAsync("seeker", listing.Id, new CreateRequestInput(1, null, null));
        await requests.AcceptAsync("donor", request.Id);
        _t.Fresh();
        var code = (await _t.Db.DonationListings.SingleAsync(l => l.Id == listing.Id)).HandoverCode!;
        return (listing.Id, request.Id, code);
    }

    private async Task<ListingStatus> StatusAsync(int listingId)
    {
        _t.Fresh();
        return (await _t.Db.DonationListings.SingleAsync(l => l.Id == listingId)).Status;
    }

    [Fact]
    public async Task Donor_WithTheRightCode_CompletesAPickupHandover()
    {
        var (listingId, requestId, code) = await AcceptedAsync();

        await _t.Handovers().ConfirmAsync("donor", requestId, code);

        Assert.Equal(ListingStatus.Completed, await StatusAsync(listingId));
    }

    [Fact]
    public async Task TheCode_MayHaveSpacesAroundIt()
    {
        var (listingId, requestId, code) = await AcceptedAsync();

        await _t.Handovers().ConfirmAsync("donor", requestId, $"  {code} ");

        Assert.Equal(ListingStatus.Completed, await StatusAsync(listingId));
    }

    [Fact]
    public async Task WrongCode_IsRejected_AndCounted()
    {
        var (listingId, requestId, code) = await AcceptedAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => _t.Handovers().ConfirmAsync("donor", requestId, WrongCode(code)));

        _t.Fresh();
        var listing = await _t.Db.DonationListings.SingleAsync(l => l.Id == listingId);
        Assert.Equal(1, listing.HandoverFailedAttempts);
        Assert.Equal(ListingStatus.Reserved, listing.Status);
    }

    [Fact]
    public async Task AfterFiveWrongCodes_EvenTheRightCodeIsLocked()
    {
        var (listingId, requestId, code) = await AcceptedAsync();
        var handovers = _t.Handovers();

        for (var i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<BusinessRuleException>(() => handovers.ConfirmAsync("donor", requestId, WrongCode(code)));
        }

        await Assert.ThrowsAsync<ConflictException>(() => handovers.ConfirmAsync("donor", requestId, code));
        Assert.Equal(ListingStatus.Reserved, await StatusAsync(listingId));
    }

    [Fact]
    public async Task TheSeeker_CannotConfirmTheirOwnHandover()
    {
        var (_, requestId, code) = await AcceptedAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Handovers().ConfirmAsync("seeker", requestId, code));
    }

    [Fact]
    public async Task AStranger_LooksLikeSomeoneWithNoSuchRequest()
    {
        var (_, requestId, code) = await AcceptedAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Handovers().ConfirmAsync("stranger", requestId, code));
    }

    [Fact]
    public async Task ConfirmingTwice_IsAConflict()
    {
        var (_, requestId, code) = await AcceptedAsync();
        var handovers = _t.Handovers();
        await handovers.ConfirmAsync("donor", requestId, code);

        await Assert.ThrowsAsync<ConflictException>(() => handovers.ConfirmAsync("donor", requestId, code));
    }

    [Fact]
    public async Task APendingRequest_CannotBeConfirmed()
    {
        var listing = await _t.AddListingAsync("donor");
        var request = await _t.Requests().CreateAsync("seeker", listing.Id, new CreateRequestInput(1, null, null));

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Handovers().ConfirmAsync("donor", request.Id, "1234"));
    }

    [Fact]
    public async Task PartnerHandover_DonorCannotConfirm_AndPharmacyMustReceiveFirst()
    {
        var pharmacy = await _t.AddPharmacyAsync("pharm");
        var (_, requestId, code) = await AcceptedAsync(HandoverMethod.PartnerPharmacy, pharmacy.Id);
        var handovers = _t.Handovers();

        await Assert.ThrowsAsync<NotFoundException>(() => handovers.ConfirmAsync("donor", requestId, code));
        await Assert.ThrowsAsync<ConflictException>(() => handovers.ConfirmAsync("pharm", requestId, code));
    }

    [Fact]
    public async Task PartnerHandover_FullFlow_ReceiveThenCode()
    {
        var pharmacy = await _t.AddPharmacyAsync("pharm");
        var (listingId, requestId, code) = await AcceptedAsync(HandoverMethod.PartnerPharmacy, pharmacy.Id);
        var handovers = _t.Handovers();

        await handovers.PharmacyReceiveAsync("pharm", listingId);

        _t.Fresh();
        var received = await _t.Db.DonationListings.SingleAsync(l => l.Id == listingId);
        Assert.Equal(ListingStatus.AwaitingVerification, received.Status);
        Assert.True(received.IsPharmacyVerified);

        await Assert.ThrowsAsync<BusinessRuleException>(() => handovers.ConfirmAsync("pharm", requestId, WrongCode(code)));
        await handovers.ConfirmAsync("pharm", requestId, code);
        Assert.Equal(ListingStatus.Completed, await StatusAsync(listingId));
    }

    [Fact]
    public async Task PharmacyReceive_Twice_IsAConflict()
    {
        var pharmacy = await _t.AddPharmacyAsync("pharm");
        var (listingId, _, _) = await AcceptedAsync(HandoverMethod.PartnerPharmacy, pharmacy.Id);
        var handovers = _t.Handovers();
        await handovers.PharmacyReceiveAsync("pharm", listingId);

        await Assert.ThrowsAsync<ConflictException>(() => handovers.PharmacyReceiveAsync("pharm", listingId));
    }

    [Fact]
    public async Task OnlyAVerifiedPharmacy_CanReceiveOrList()
    {
        var pharmacy = await _t.AddPharmacyAsync("pharm");
        var (listingId, _, _) = await AcceptedAsync(HandoverMethod.PartnerPharmacy, pharmacy.Id);
        var handovers = _t.Handovers();

        await Assert.ThrowsAsync<ForbiddenException>(() => handovers.PharmacyReceiveAsync("donor", listingId));
        await Assert.ThrowsAsync<ForbiddenException>(() => handovers.ListForPartnerAsync("seeker"));

        // The context was cleared by AcceptedAsync, so load the pharmacy again before changing it.
        var tracked = await _t.Db.PartnerProfiles.SingleAsync(p => p.Id == pharmacy.Id);
        tracked.IsVerified = false;
        await _t.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ForbiddenException>(() => handovers.PharmacyReceiveAsync("pharm", listingId));
    }

    [Fact]
    public async Task APharmacy_CannotReceiveAnotherPharmacysListing()
    {
        var mine = await _t.AddPharmacyAsync("pharm");
        await _t.AddUserAsync("pharm2", "Other Pharmacy");
        var other = await _t.AddPharmacyAsync("pharm2");
        var (listingId, _, _) = await AcceptedAsync(HandoverMethod.PartnerPharmacy, other.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => _t.Handovers().PharmacyReceiveAsync("pharm", listingId));
        Assert.NotEqual(mine.Id, other.Id);
    }

    [Fact]
    public async Task PartnerList_ShowsTheReservedListingWithTheSeeker()
    {
        var pharmacy = await _t.AddPharmacyAsync("pharm");
        var (listingId, _, _) = await AcceptedAsync(HandoverMethod.PartnerPharmacy, pharmacy.Id);

        var list = await _t.Handovers().ListForPartnerAsync("pharm");

        var item = Assert.Single(list);
        Assert.Equal(listingId, item.ListingId);
        Assert.Equal("Panadol", item.ItemName);
        Assert.Equal("Test Seeker", item.SeekerName);
        Assert.Equal(ListingStatus.Reserved, item.Status);
    }
}