using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings.Geo;

namespace Shefaa.Services.Needs;

/// <summary>Limits for medicine needs. Values are our assumption; confirm with the team.</summary>
public class NeedOptions
{
    public int MaxActivePerSeeker { get; set; } = 5;

    public int DefaultRadiusKm { get; set; } = 25;
}

/// <summary>"Medicine Needed" requests with urgency (BE2-13, FR-022).</summary>
public interface INeedService
{
    Task<NeedDto> CreateAsync(string seekerId, CreateNeedRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<NeedDto>> ListMineAsync(string seekerId, NeedStatus? status, CancellationToken ct = default);

    /// <summary>The owner closes the need (it was fulfilled). 409 when it is already closed.</summary>
    Task FulfillAsync(string seekerId, int needId, CancellationToken ct = default);

    /// <summary>Active needs for donors, most urgent first, then newest.</summary>
    Task<IReadOnlyList<PublicNeedDto>> ListActiveAsync(int? medicineId, string? governorate, NeedUrgency? urgency, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Active needs that a listing answers: same medicine and, when the need has a location, inside its radius. For BE3 alerts.</summary>
    Task<IReadOnlyList<NeedMatchDto>> FindMatchesForListingAsync(int listingId, CancellationToken ct = default);
}

/// <inheritdoc />
public class NeedService(IUnitOfWork uow, NeedOptions options, TimeProvider time) : INeedService
{
    private const int MaxPageSize = 50;

    /// <inheritdoc />
    public async Task<NeedDto> CreateAsync(string seekerId, CreateNeedRequest request, CancellationToken ct = default)
    {
        var medicine = await uow.Repository<Medicine>().Query()
                           .Where(m => m.Id == request.MedicineId)
                           .Select(m => m.BrandName)
                           .FirstOrDefaultAsync(ct)
                       ?? throw new NotFoundException("Medicine not found.");

        var needs = uow.Repository<MedicineNeed>().Query().Where(n => n.SeekerId == seekerId && n.Status == NeedStatus.Active);

        if (await needs.AnyAsync(n => n.MedicineId == request.MedicineId, ct))
        {
            throw new ConflictException("You already have an active request for this medicine.");
        }

        if (await needs.CountAsync(ct) >= options.MaxActivePerSeeker)
        {
            throw new BusinessRuleException($"You can have at most {options.MaxActivePerSeeker} active requests. Close one first.");
        }

        var hasLocation = request.Lat is not null && request.Lng is not null;
        var need = new MedicineNeed
        {
            SeekerId = seekerId,
            MedicineId = request.MedicineId,
            Urgency = request.Urgency,
            LocationLat = request.Lat,
            LocationLng = request.Lng,
            RadiusKm = hasLocation ? request.RadiusKm ?? options.DefaultRadiusKm : null,
            Governorate = InputSanitizer.Clean(request.Governorate) ?? string.Empty,
            Status = NeedStatus.Active,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };

        await uow.Repository<MedicineNeed>().AddAsync(need, ct);
        await uow.SaveChangesAsync(ct);

        return ToDto(need, medicine);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NeedDto>> ListMineAsync(string seekerId, NeedStatus? status, CancellationToken ct = default)
    {
        var needs = uow.Repository<MedicineNeed>().Query().Where(n => n.SeekerId == seekerId);

        if (status is not null)
        {
            needs = needs.Where(n => n.Status == status);
        }

        var rows = await needs
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new { Need = n, Name = n.Medicine!.BrandName })
            .ToListAsync(ct);

        return rows.Select(r => ToDto(r.Need, r.Name)).ToList();
    }

    /// <inheritdoc />
    public async Task FulfillAsync(string seekerId, int needId, CancellationToken ct = default)
    {
        var need = await uow.Repository<MedicineNeed>().Query()
                       .FirstOrDefaultAsync(n => n.Id == needId && n.SeekerId == seekerId, ct)
                   ?? throw new NotFoundException("Request not found.");

        if (need.Status != NeedStatus.Active)
        {
            throw new ConflictException("This request is already closed.");
        }

        need.Status = NeedStatus.Fulfilled;
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PublicNeedDto>> ListActiveAsync(
        int? medicineId, string? governorate, NeedUrgency? urgency, int page, int pageSize, CancellationToken ct = default)
    {
        var needs = uow.Repository<MedicineNeed>().Query().Where(n => n.Status == NeedStatus.Active);

        if (medicineId is not null) needs = needs.Where(n => n.MedicineId == medicineId);
        if (urgency is not null) needs = needs.Where(n => n.Urgency == urgency);

        var gov = governorate?.Trim();
        if (!string.IsNullOrEmpty(gov)) needs = needs.Where(n => n.Governorate == gov);

        return await needs
            .OrderByDescending(n => n.Urgency == NeedUrgency.Critical ? 2 : n.Urgency == NeedUrgency.Urgent ? 1 : 0)
            .ThenByDescending(n => n.CreatedAt)
            .Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, MaxPageSize))
            .Take(Math.Clamp(pageSize, 1, MaxPageSize))
            .Select(n => new PublicNeedDto(n.Id, n.MedicineId, n.Medicine!.BrandName, n.Urgency, n.Governorate, n.CreatedAt))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NeedMatchDto>> FindMatchesForListingAsync(int listingId, CancellationToken ct = default)
    {
        var listing = await uow.Repository<DonationListing>().Query()
                          .Where(l => l.Id == listingId)
                          .Select(l => new { l.MedicineId, l.LocationLat, l.LocationLng })
                          .FirstOrDefaultAsync(ct)
                      ?? throw new NotFoundException("Listing not found.");

        if (listing.MedicineId is null) return [];

        var needs = await uow.Repository<MedicineNeed>().Query()
            .Where(n => n.MedicineId == listing.MedicineId && n.Status == NeedStatus.Active)
            .ToListAsync(ct);

        return needs
            .Where(n => n.LocationLat is null
                        || GeoMath.DistanceKm(n.LocationLat.Value, n.LocationLng!.Value, listing.LocationLat, listing.LocationLng)
                           <= (n.RadiusKm ?? options.DefaultRadiusKm))
            .OrderByDescending(n => n.Urgency)
            .ThenBy(n => n.CreatedAt)
            .Select(n => new NeedMatchDto(n.Id, n.SeekerId, n.Urgency))
            .ToList();
    }

    private static NeedDto ToDto(MedicineNeed n, string medicineName)
        => new(n.Id, n.MedicineId, medicineName, n.Urgency, n.Governorate, n.LocationLat, n.LocationLng, n.RadiusKm, n.Status, n.CreatedAt);
}