using Shefaa.Core.Entities;
using Shefaa.Core.Enums;

namespace Shefaa.Services.Listings.Handover;

/// <summary>A place revealed to the seeker once the donor accepts the request (BE2-09).</summary>
public record RevealedLocation(string Description, double Lat, double Lng);

/// <summary>One way of handing the item over (Strategy pattern, BE2-05, FR-015).</summary>
public interface IHandoverStrategy
{
    HandoverMethod Method { get; }

    /// <summary>The listing must name a verified partner pharmacy.</summary>
    bool RequiresPartner { get; }

    /// <summary>What the seeker may see after acceptance. Null means nothing: the two arrange the meeting in chat.</summary>
    RevealedLocation? LocationForSeeker(DonationListing listing, PartnerProfile? partner);
}

/// <summary>Donor and seeker meet; the place is agreed in chat, so no address is revealed.</summary>
public class InPersonHandover : IHandoverStrategy
{
    public HandoverMethod Method => HandoverMethod.InPerson;

    public bool RequiresPartner => false;

    public RevealedLocation? LocationForSeeker(DonationListing listing, PartnerProfile? partner) => null;
}

/// <summary>The seeker collects from the donor, so the donor's exact address is revealed.</summary>
public class PickupHandover : IHandoverStrategy
{
    public HandoverMethod Method => HandoverMethod.Pickup;

    public bool RequiresPartner => false;

    public RevealedLocation? LocationForSeeker(DonationListing listing, PartnerProfile? partner)
        => new(listing.Location, listing.LocationLat, listing.LocationLng);
}

/// <summary>Handover at a partner pharmacy; the donor's home address stays private (FR-013, FR-029).</summary>
public class PartnerPharmacyHandover : IHandoverStrategy
{
    public HandoverMethod Method => HandoverMethod.PartnerPharmacy;

    public bool RequiresPartner => true;

    public RevealedLocation? LocationForSeeker(DonationListing listing, PartnerProfile? partner)
        => partner?.LocationLat is { } lat && partner.LocationLng is { } lng
            ? new RevealedLocation(partner.Name, lat, lng)
            : null;
}

/// <summary>Finds the strategy for a handover method.</summary>
public class HandoverStrategyFactory(IEnumerable<IHandoverStrategy> strategies)
{
    private readonly Dictionary<HandoverMethod, IHandoverStrategy> _byMethod = strategies.ToDictionary(s => s.Method);

    public IHandoverStrategy For(HandoverMethod method) => _byMethod[method];
}