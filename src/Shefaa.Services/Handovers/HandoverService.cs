using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings.State;

namespace Shefaa.Services.Handovers;

/// <summary>Completes a donation with the 4-digit code and lets partner pharmacies verify medicine (BE2-12, FR-027, FR-029).</summary>
public interface IHandoverService
{
    /// <summary>
    /// Completes the handover with the seeker's code. Who may enter it depends on the handover method:
    /// the donor for in-person and pickup, the partner pharmacy for partner handover (after it has received the medicine).
    /// </summary>
    Task ConfirmAsync(string userId, int requestId, string code, CancellationToken ct = default);

    /// <summary>The partner pharmacy received the medicine and checked it: the listing gets the Pharmacy Verified badge.</summary>
    Task PharmacyReceiveAsync(string userId, int listingId, CancellationToken ct = default);

    /// <summary>Reserved listings that go through the caller's pharmacy.</summary>
    Task<IReadOnlyList<PartnerHandoverDto>> ListForPartnerAsync(string userId, CancellationToken ct = default);
}

/// <inheritdoc />
public class HandoverService(IUnitOfWork uow, UserManager<ApplicationUser> users) : IHandoverService
{
    private const int MaxWrongCodes = 5;

    /// <inheritdoc />
    public async Task ConfirmAsync(string userId, int requestId, string code, CancellationToken ct = default)
    {
        var request = await uow.Repository<DonationRequest>().Query()
                          .Include(r => r.Listing)
                          .FirstOrDefaultAsync(r => r.Id == requestId && r.Status == RequestStatus.Accepted, ct)
                      ?? throw new NotFoundException("Request not found.");

        var listing = request.Listing!;
        var viaPharmacy = listing.HandoverMethod == HandoverMethod.PartnerPharmacy;

        var partnerId = viaPharmacy ? await PartnerIdAsync(userId, ct) : null;
        var allowed = viaPharmacy
            ? partnerId is not null && listing.PartnerId == partnerId
            : listing.DonorId == userId;
        if (!allowed) throw new NotFoundException("Request not found.");

        var expected = viaPharmacy ? ListingStatus.AwaitingVerification : ListingStatus.Reserved;
        if (listing.Status != expected)
        {
            throw new ConflictException(viaPharmacy
                ? "The pharmacy must receive and verify the medicine first."
                : "This listing is not waiting for a handover.");
        }

        if (listing.HandoverFailedAttempts >= MaxWrongCodes)
        {
            throw new ConflictException("Too many wrong codes. The handover is locked.");
        }

        if (!CodesMatch(listing.HandoverCode, code))
        {
            listing.HandoverFailedAttempts++;
            await uow.SaveChangesAsync(ct);
            throw new BusinessRuleException("Incorrect code.");
        }

        ListingStateMachine.Transition(listing, ListingStatus.Completed);
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task PharmacyReceiveAsync(string userId, int listingId, CancellationToken ct = default)
    {
        var partnerId = await PartnerIdAsync(userId, ct)
                        ?? throw new ForbiddenException("Only a verified partner pharmacy can do this.");

        var listing = await uow.Repository<DonationListing>().Query()
                          .FirstOrDefaultAsync(l => l.Id == listingId && l.PartnerId == partnerId
                                                    && l.HandoverMethod == HandoverMethod.PartnerPharmacy, ct)
                      ?? throw new NotFoundException("Listing not found.");

        // 409 unless the listing is Reserved.
        ListingStateMachine.Transition(listing, ListingStatus.AwaitingVerification);
        listing.IsPharmacyVerified = true;
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PartnerHandoverDto>> ListForPartnerAsync(string userId, CancellationToken ct = default)
    {
        var partnerId = await PartnerIdAsync(userId, ct)
                        ?? throw new ForbiddenException("Only a verified partner pharmacy can do this.");

        var rows = await uow.Repository<DonationRequest>().Query()
            .Where(r => r.Status == RequestStatus.Accepted
                        && r.Listing!.PartnerId == partnerId
                        && r.Listing.HandoverMethod == HandoverMethod.PartnerPharmacy
                        && (r.Listing.Status == ListingStatus.Reserved || r.Listing.Status == ListingStatus.AwaitingVerification))
            .OrderBy(r => r.CreatedAt)
            .Select(r => new
            {
                ListingId = r.ListingId,
                RequestId = r.Id,
                Item = r.Listing!.Medicine != null ? r.Listing.Medicine.BrandName : r.Listing.EquipmentType!.Name,
                r.Listing.Quantity,
                r.Listing.ExpiryDate,
                r.Listing.Status,
                r.SeekerId,
            })
            .ToListAsync(ct);

        var seekerIds = rows.Select(r => r.SeekerId).Distinct().ToList();
        var names = await users.Users
            .Where(u => seekerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName ?? string.Empty, ct);

        return rows.Select(r => new PartnerHandoverDto(
            r.ListingId, r.RequestId, r.Item, r.Quantity, r.ExpiryDate, r.Status,
            names.GetValueOrDefault(r.SeekerId, string.Empty))).ToList();
    }

    private async Task<int?> PartnerIdAsync(string userId, CancellationToken ct)
        => await uow.Repository<PartnerProfile>().Query()
            .Where(p => p.UserId == userId && p.IsVerified && p.PartnerType == PartnerType.Pharmacy)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(ct);

    private static bool CodesMatch(string? expected, string? given)
    {
        if (expected is null || given is null) return false;
        var a = Encoding.UTF8.GetBytes(expected);
        var b = Encoding.UTF8.GetBytes(given.Trim());
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}