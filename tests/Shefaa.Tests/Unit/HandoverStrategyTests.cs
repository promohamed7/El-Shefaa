using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Services.Listings.Handover;
using Xunit;

namespace Shefaa.Tests.Unit;

public class HandoverStrategyTests
{
    private static readonly HandoverStrategyFactory Factory =
        new([new InPersonHandover(), new PickupHandover(), new PartnerPharmacyHandover()]);

    private static DonationListing Listing() => new()
    {
        Location = "12 Secret Street",
        LocationLat = 31.2,
        LocationLng = 29.9,
    };

    [Theory]
    [InlineData(HandoverMethod.InPerson)]
    [InlineData(HandoverMethod.Pickup)]
    [InlineData(HandoverMethod.PartnerPharmacy)]
    public void Factory_ReturnsTheStrategyOfTheMethod(HandoverMethod method)
    {
        Assert.Equal(method, Factory.For(method).Method);
    }

    [Fact]
    public void InPerson_RevealsNothing()
    {
        Assert.Null(Factory.For(HandoverMethod.InPerson).LocationForSeeker(Listing(), null));
    }

    [Fact]
    public void Pickup_RevealsTheDonorsAddress()
    {
        var place = Factory.For(HandoverMethod.Pickup).LocationForSeeker(Listing(), null);

        Assert.NotNull(place);
        Assert.Equal("12 Secret Street", place.Description);
        Assert.Equal(31.2, place.Lat);
        Assert.Equal(29.9, place.Lng);
    }

    [Fact]
    public void PartnerPharmacy_RevealsThePharmacyNotTheDonor()
    {
        var pharmacy = new PartnerProfile { Name = "Test Pharmacy", LocationLat = 31.3, LocationLng = 30.0 };

        var place = Factory.For(HandoverMethod.PartnerPharmacy).LocationForSeeker(Listing(), pharmacy);

        Assert.NotNull(place);
        Assert.Equal("Test Pharmacy", place.Description);
        Assert.Equal(31.3, place.Lat);
        Assert.DoesNotContain("Secret", place.Description);
    }

    [Fact]
    public void PartnerPharmacy_WithoutKnownLocation_RevealsNothing()
    {
        var pharmacy = new PartnerProfile { Name = "Test Pharmacy" };

        Assert.Null(Factory.For(HandoverMethod.PartnerPharmacy).LocationForSeeker(Listing(), pharmacy));
        Assert.Null(Factory.For(HandoverMethod.PartnerPharmacy).LocationForSeeker(Listing(), null));
    }

    [Fact]
    public void OnlyPartnerHandover_RequiresAPartner()
    {
        Assert.False(Factory.For(HandoverMethod.InPerson).RequiresPartner);
        Assert.False(Factory.For(HandoverMethod.Pickup).RequiresPartner);
        Assert.True(Factory.For(HandoverMethod.PartnerPharmacy).RequiresPartner);
    }
}