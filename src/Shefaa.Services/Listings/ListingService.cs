using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings.Safety;
using Shefaa.Services.Listings.State;
using Shefaa.Services.Listings.Geo;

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

    Task<ListingDto> AddImageAsync(string donorId, int listingId, ImageUpload upload, ListingImageType imageType, CancellationToken ct = default);

    Task RemoveImageAsync(string donorId, int listingId, int imageId, CancellationToken ct = default);

    /// <summary>Pauses an Available listing (FR-016).</summary>
    Task<ListingDto> PauseAsync(string donorId, int listingId, CancellationToken ct = default);

    /// <summary>Resumes a Paused listing. The safety rules run again, since the expiry date may have passed.</summary>
    Task<ListingDto> ResumeAsync(string donorId, int listingId, CancellationToken ct = default);

    /// <summary>A listing as any signed-in user sees it. Only listings visible in search are returned (others are 404).</summary>
    Task<PublicListingDto> GetPublicAsync(int listingId, double? lat, double? lng, CancellationToken ct = default);

    /// <summary>Searches available listings by name, ingredient or category, with distance filter and sort (BE2-06).</summary>
    Task<IReadOnlyList<PublicListingDto>> SearchAsync(SearchListingsRequest request, CancellationToken ct = default);
}

/// <inheritdoc />
public class ListingService(IUnitOfWork uow, IFileStorage storage, IListingSafetyService safety) : IListingService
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

    private const int MaxPageSize = 50;
    private const int MaxDistanceCandidates = 1000;

    /// <summary>
    /// Public listings carry the area, not the address (US-004): coordinates rounded to two decimals, a cell of about
    /// one kilometre, enough to place the listing on a map (US-005) and too coarse to find a door.
    /// </summary>
    private const int AreaDecimals = 2;

    private static readonly Expression<Func<DonationListing, PublicListingDto>> ToPublic = l => new PublicListingDto(
        l.Id,
        l.ListingType,
        l.MedicineId,
        l.EquipmentTypeId,
        l.Medicine != null ? l.Medicine.BrandName : l.EquipmentType!.Name,
        l.Quantity,
        l.ExpiryDate,
        l.Condition,
        l.District,
        l.Governorate,
        l.HandoverMethod,
        l.IsPharmacyVerified,
        l.CreatedAt,
        (double?)null,
        l.Images.Select(i => i.FileUrl).ToList(),
        Math.Round(l.LocationLat, AreaDecimals),
        Math.Round(l.LocationLng, AreaDecimals));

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
        await safety.EnsureSafeAsync(
    new ListingSafetyContext(request.ListingType, request.MedicineId, request.ExpiryDate, request.HandoverMethod, request.PartnerId), ct);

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

        await safety.EnsureSafeAsync(
            new ListingSafetyContext(listing.ListingType, listing.MedicineId, request.ExpiryDate, request.HandoverMethod, request.PartnerId), ct);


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
        var listing = await FindOwnedAsync(donorId, listingId, ct);
        ListingStateMachine.Transition(listing, ListingStatus.Cancelled);
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<ListingDto> PauseAsync(string donorId, int listingId, CancellationToken ct = default)
    {
        var listing = await FindOwnedAsync(donorId, listingId, ct);
        ListingStateMachine.Transition(listing, ListingStatus.Paused);
        await uow.SaveChangesAsync(ct);
        return await GetMineAsync(donorId, listingId, ct);
    }

    /// <inheritdoc />
    public async Task<ListingDto> ResumeAsync(string donorId, int listingId, CancellationToken ct = default)
    {
        var listing = await FindOwnedAsync(donorId, listingId, ct);
        ListingStateMachine.EnsureCanTransition(listing.Status, ListingStatus.Available);

        await safety.EnsureSafeAsync(
            new ListingSafetyContext(listing.ListingType, listing.MedicineId, listing.ExpiryDate, listing.HandoverMethod, listing.PartnerId), ct);

        ListingStateMachine.Transition(listing, ListingStatus.Available);
        await uow.SaveChangesAsync(ct);
        return await GetMineAsync(donorId, listingId, ct);
    }

    /// <inheritdoc />
    public async Task<ListingDto> AddImageAsync(string donorId, int listingId, ImageUpload upload, ListingImageType imageType, CancellationToken ct = default)
    {
        await FindEditableAsync(donorId, listingId, ct);

        var count = await uow.Repository<ListingImage>().Query().CountAsync(i => i.ListingId == listingId, ct);
        if (count >= ImageRules.MaxImagesPerListing)
        {
            throw new ConflictException($"A listing can have at most {ImageRules.MaxImagesPerListing} photos.");
        }

        var url = await storage.SaveAsync(upload.Content, ImageRules.ExtensionFor(upload.ContentType), ct);

        await uow.Repository<ListingImage>().AddAsync(
            new ListingImage { ListingId = listingId, FileUrl = url, ImageType = imageType }, ct);
        await uow.SaveChangesAsync(ct);

        return await GetMineAsync(donorId, listingId, ct);
    }

    /// <inheritdoc />
    public async Task RemoveImageAsync(string donorId, int listingId, int imageId, CancellationToken ct = default)
    {
        await FindEditableAsync(donorId, listingId, ct);

        var image = await uow.Repository<ListingImage>().Query()
                        .FirstOrDefaultAsync(i => i.Id == imageId && i.ListingId == listingId, ct)
                    ?? throw new NotFoundException("Image not found.");

        uow.Repository<ListingImage>().Remove(image);
        await uow.SaveChangesAsync(ct);
        await storage.DeleteAsync(image.FileUrl, ct);
    }
    /// <inheritdoc />
    public async Task<PublicListingDto> GetPublicAsync(int listingId, double? lat, double? lng, CancellationToken ct = default)
    {
        var listing = await uow.Repository<DonationListing>().Query()
                          .Include(l => l.Medicine)
                          .Include(l => l.EquipmentType)
                          .Include(l => l.Images)
                          .FirstOrDefaultAsync(l => l.Id == listingId, ct);

        if (listing is null || !ListingStateMachine.For(listing.Status).IsVisibleInSearch)
        {
            throw new NotFoundException("Listing not found.");
        }

        double? distance = lat is not null && lng is not null
            ? Math.Round(GeoMath.DistanceKm(lat.Value, lng.Value, listing.LocationLat, listing.LocationLng), 1)
            : null;

        return new PublicListingDto(
            listing.Id,
            listing.ListingType,
            listing.MedicineId,
            listing.EquipmentTypeId,
            listing.Medicine?.BrandName ?? listing.EquipmentType!.Name,
            listing.Quantity,
            listing.ExpiryDate,
            listing.Condition,
            listing.District,
            listing.Governorate,
            listing.HandoverMethod,
            listing.IsPharmacyVerified,
            listing.CreatedAt,
            distance,
            listing.Images.Select(i => i.FileUrl).ToList(),
            Math.Round(listing.LocationLat, AreaDecimals),
            Math.Round(listing.LocationLng, AreaDecimals));
    }
    /// <inheritdoc />
    public async Task<IReadOnlyList<PublicListingDto>> SearchAsync(SearchListingsRequest request, CancellationToken ct = default)
    {
        if ((request.Lat is null) != (request.Lng is null))
        {
            throw new BusinessRuleException("Send both lat and lng, or neither.");
        }

        var hasPoint = request.Lat is not null && request.Lng is not null;
        if (hasPoint && (request.Lat is < -90 or > 90 || request.Lng is < -180 or > 180))
        {
            throw new BusinessRuleException("lat must be between -90 and 90, and lng between -180 and 180.");
        }

        if (request.RadiusKm is not null && (!hasPoint || request.RadiusKm <= 0 || request.RadiusKm > 500))
        {
            throw new BusinessRuleException("radiusKm needs lat and lng and must be between 0 and 500.");
        }

        if (request.Sort == ListingSort.Nearest && !hasPoint)
        {
            throw new BusinessRuleException("Sorting by distance needs lat and lng.");
        }

        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        // Only states that the state machine shows in search; medicine listings need two photos (FR-009).
        var visible = Enum.GetValues<ListingStatus>().Where(s => ListingStateMachine.For(s).IsVisibleInSearch).ToList();
        var query = uow.Repository<DonationListing>().Query()
            .Where(l => visible.Contains(l.Status))
            .Where(l => l.ListingType != ListingType.Medicine || l.Images.Count >= 2);

        if (request.ListingType is not null)
        {
            query = query.Where(l => l.ListingType == request.ListingType);
        }

        if (request.CategoryId is not null)
        {
            query = query.Where(l => l.Medicine != null && l.Medicine.CategoryId == request.CategoryId);
        }

        if (request.EquipmentTypeId is not null)
        {
            query = query.Where(l => l.EquipmentTypeId == request.EquipmentTypeId);
        }

        var term = request.Query?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(l =>
                (l.Medicine != null && (l.Medicine.BrandName.ToLower().Contains(term) ||
                                        l.Medicine.Ingredients.Any(i => i.ActiveIngredient!.Name.ToLower().Contains(term)))) ||
                (l.EquipmentType != null && l.EquipmentType.Name.ToLower().Contains(term)));
        }

        if (!hasPoint)
        {
            var ordered = request.Sort == ListingSort.ExpirySoonest
                ? query.OrderBy(l => l.ExpiryDate == null).ThenBy(l => l.ExpiryDate)
                : query.OrderByDescending(l => l.CreatedAt);

            return await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(ToPublic).ToListAsync(ct);
        }

        var lat = request.Lat!.Value;
        var lng = request.Lng!.Value;

        // Narrow in SQL with a rectangle around the caller, then measure the real distance in memory.
        if (request.RadiusKm is not null)
        {
            var box = GeoMath.BoundingBox(lat, lng, request.RadiusKm.Value);
            query = query.Where(l => l.LocationLat >= box.MinLat && l.LocationLat <= box.MaxLat &&
                                     l.LocationLng >= box.MinLng && l.LocationLng <= box.MaxLng);
        }

        var rows = await query
            .OrderByDescending(l => l.CreatedAt)
            .Take(MaxDistanceCandidates)
            .Select(l => new { l.Id, l.LocationLat, l.LocationLng, l.CreatedAt, l.ExpiryDate })
            .ToListAsync(ct);

        var near = rows
            .Select(x => new
            {
                x.Id,
                x.CreatedAt,
                x.ExpiryDate,
                Km = Math.Round(GeoMath.DistanceKm(lat, lng, x.LocationLat, x.LocationLng), 1),
            })
            .Where(x => request.RadiusKm is null || x.Km <= request.RadiusKm);

        var sorted = request.Sort switch
        {
            ListingSort.Nearest => near.OrderBy(x => x.Km),
            ListingSort.ExpirySoonest => near.OrderBy(x => x.ExpiryDate is null).ThenBy(x => x.ExpiryDate),
            _ => near.OrderByDescending(x => x.CreatedAt),
        };

        var pageRows = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var ids = pageRows.Select(x => x.Id).ToList();

        var dtos = await uow.Repository<DonationListing>().Query()
            .Where(l => ids.Contains(l.Id))
            .Select(ToPublic)
            .ToListAsync(ct);

        return pageRows.Select(x => dtos.First(d => d.Id == x.Id) with { DistanceKm = x.Km }).ToList();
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
    private async Task<DonationListing> FindOwnedAsync(string donorId, int listingId, CancellationToken ct)
        => await uow.Repository<DonationListing>().Query()
               .FirstOrDefaultAsync(l => l.Id == listingId && l.DonorId == donorId, ct)
           ?? throw new NotFoundException("Listing not found.");

    /// <summary>Like <see cref="FindOwnedAsync"/>, but only for states in which the details may be edited.</summary>
    private async Task<DonationListing> FindEditableAsync(string donorId, int listingId, CancellationToken ct)
    {
        var listing = await FindOwnedAsync(donorId, listingId, ct);

        if (!ListingStateMachine.For(listing.Status).CanEdit)
        {
            throw new ConflictException("Only an available or paused listing can be changed.");
        }

        return listing;
    }
}