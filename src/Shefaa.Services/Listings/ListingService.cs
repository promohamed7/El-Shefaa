using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Listings;

/// <summary>A donor's own donation listings: create, edit, cancel, history and impact (BE2-02).</summary>
public interface IListingService
{
    Task<ListingDto> CreateAsync(string donorId, CreateListingRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<ListingDto>> ListMineAsync(string donorId, ListingStatus? status, CancellationToken ct = default);

    Task<ListingDto> GetMineAsync(string donorId, int listingId, CancellationToken ct = default);

    Task<ListingDto> UpdateAsync(string donorId, int listingId, UpdateListingRequest request, CancellationToken ct = default);

    /// <summary>Cancels the donor's listing. The row is kept so history and impact stay correct.</summary>
    Task CancelAsync(string donorId, int listingId, CancellationToken ct = default);

    Task<DonorImpactDto> GetImpactAsync(string donorId, CancellationToken ct = default);
}

/// <inheritdoc />
public class ListingService(IUnitOfWork uow) : IListingService
{
    private static readonly Expression<Func<DonationListing, ListingDto>> ToDto = l => new ListingDto(
        l.Id,
        l.ListingType,
        l.MedicineId,
        l.EquipmentTypeId,
        l.Medicine != null ? l.Medicine.BrandName : l.EquipmentType!.Name,
        l.Quantity,
        l.ExpiryDate,
        l.Condition,
        l.Location,
        l.LocationLat,
        l.LocationLng,
        l.District,
        l.Governorate,
        l.HandoverMethod,
        l.PartnerId,
        l.Status,
        l.IsPharmacyVerified,
        l.CreatedAt,
        l.Images.Select(i => i.FileUrl).ToList());

    /// <inheritdoc />
    public async Task<ListingDto> CreateAsync(string donorId, CreateListingRequest request, CancellationToken ct = default)
    {
        // The item must exist in the catalog. Banned, expiry and cold-chain rules come in BE2-03.
        if (request.ListingType == ListingType.Medicine)
        {
            var medicineExists = await uow.Repository<Medicine>().Query().AnyAsync(m => m.Id == request.MedicineId, ct);
            if (!medicineExists) throw new NotFoundException("Medicine not found.");
        }
        else
        {
            var equipmentExists = await uow.Repository<EquipmentType>().Query().AnyAsync(e => e.Id == request.EquipmentTypeId, ct);
            if (!equipmentExists) throw new NotFoundException("Equipment type not found.");
        }

        var isMedicine = request.ListingType == ListingType.Medicine;
        var listing = new DonationListing
        {
            DonorId = donorId,
            ListingType = request.ListingType,
            MedicineId = isMedicine ? request.MedicineId : null,
            EquipmentTypeId = isMedicine ? null : request.EquipmentTypeId,
            Quantity = request.Quantity,
            ExpiryDate = isMedicine ? request.ExpiryDate : null,
            Condition = InputSanitizer.Clean(request.Condition) ?? string.Empty,
            Location = InputSanitizer.Clean(request.Location) ?? string.Empty,
            LocationLat = request.LocationLat,
            LocationLng = request.LocationLng,
            District = InputSanitizer.Clean(request.District) ?? string.Empty,
            Governorate = InputSanitizer.Clean(request.Governorate) ?? string.Empty,
            HandoverMethod = request.HandoverMethod,
            PartnerId = request.PartnerId,
            Status = ListingStatus.Available,
            CreatedAt = DateTime.UtcNow,
        };

        await uow.Repository<DonationListing>().AddAsync(listing, ct);
        await uow.SaveChangesAsync(ct);

        return await GetMineAsync(donorId, listing.Id, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ListingDto>> ListMineAsync(string donorId, ListingStatus? status, CancellationToken ct = default)
    {
        var listings = uow.Repository<DonationListing>().Query().Where(l => l.DonorId == donorId);

        if (status is not null)
        {
            listings = listings.Where(l => l.Status == status);
        }

        return await listings
            .OrderByDescending(l => l.CreatedAt)
            .Select(ToDto)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<ListingDto> GetMineAsync(string donorId, int listingId, CancellationToken ct = default)
        => await uow.Repository<DonationListing>().Query()
               .Where(l => l.Id == listingId && l.DonorId == donorId)
               .Select(ToDto)
               .FirstOrDefaultAsync(ct)
           ?? throw new NotFoundException("Listing not found.");

    /// <inheritdoc />
    public async Task<ListingDto> UpdateAsync(string donorId, int listingId, UpdateListingRequest request, CancellationToken ct = default)
    {
        var listing = await FindEditableAsync(donorId, listingId, ct);

        listing.Quantity = request.Quantity;
        listing.ExpiryDate = listing.ListingType == ListingType.Medicine ? request.ExpiryDate : null;
        listing.Condition = InputSanitizer.Clean(request.Condition) ?? string.Empty;
        listing.Location = InputSanitizer.Clean(request.Location) ?? string.Empty;
        listing.LocationLat = request.LocationLat;
        listing.LocationLng = request.LocationLng;
        listing.District = InputSanitizer.Clean(request.District) ?? string.Empty;
        listing.Governorate = InputSanitizer.Clean(request.Governorate) ?? string.Empty;
        listing.HandoverMethod = request.HandoverMethod;
        listing.PartnerId = request.PartnerId;

        await uow.SaveChangesAsync(ct);
        return await GetMineAsync(donorId, listingId, ct);
    }

    /// <inheritdoc />
    public async Task CancelAsync(string donorId, int listingId, CancellationToken ct = default)
    {
        var listing = await FindEditableAsync(donorId, listingId, ct);
        listing.Status = ListingStatus.Cancelled;
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<DonorImpactDto> GetImpactAsync(string donorId, CancellationToken ct = default)
    {
        var counts = await uow.Repository<DonationListing>().Query()
            .Where(l => l.DonorId == donorId)
            .GroupBy(l => l.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var completed = counts.Where(c => c.Status == ListingStatus.Completed).Sum(c => c.Count);
        var active = counts
            .Where(c => c.Status is not (ListingStatus.Completed or ListingStatus.Cancelled or ListingStatus.Expired))
            .Sum(c => c.Count);

        return new DonorImpactDto(completed, active, counts.Sum(c => c.Count));
    }

    /// <summary>Finds the donor's own listing. A listing owned by someone else looks like a missing one (404).</summary>
    private async Task<DonationListing> FindEditableAsync(string donorId, int listingId, CancellationToken ct)
    {
        var listing = await uow.Repository<DonationListing>().Query()
                          .FirstOrDefaultAsync(l => l.Id == listingId && l.DonorId == donorId, ct)
                      ?? throw new NotFoundException("Listing not found.");

        if (listing.Status is not (ListingStatus.Available or ListingStatus.Paused))
        {
            throw new ConflictException("Only an available or paused listing can be changed.");
        }

        return listing;
    }
}