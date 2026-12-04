using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Shortages;

/// <summary>Aggregated, anonymous shortage data per governorate for the public heatmap (BE3-10, FR-052).</summary>
public interface IShortageService
{
    /// <summary>
    /// Counts active medicine needs (by urgency), open blood requests and available listings per governorate.
    /// With <paramref name="medicineId"/>, needs and listings are limited to that medicine and blood requests are left out.
    /// Only counts are returned, never users or exact locations.
    /// </summary>
    Task<ShortageHeatmapDto> GetHeatmapAsync(int? medicineId, CancellationToken ct = default);
}

/// <inheritdoc />
public class ShortageService(IUnitOfWork uow, TimeProvider time) : IShortageService
{
    /// <summary>Demand weight of one open blood request (blood cannot wait).</summary>
    public const int BloodWeight = 3;

    /// <inheritdoc />
    public async Task<ShortageHeatmapDto> GetHeatmapAsync(int? medicineId, CancellationToken ct = default)
    {
        var needQuery = uow.Repository<MedicineNeed>().Query().Where(n => n.Status == NeedStatus.Active);
        var listingQuery = uow.Repository<DonationListing>().Query()
            .Where(l => l.Status == ListingStatus.Available && l.MedicineId != null);
        if (medicineId is not null)
        {
            needQuery = needQuery.Where(n => n.MedicineId == medicineId);
            listingQuery = listingQuery.Where(l => l.MedicineId == medicineId);
        }

        // Grouping runs in the database; only small aggregates come back.
        var needs = await needQuery
            .GroupBy(n => new { n.Governorate, n.Urgency })
            .Select(g => new { g.Key.Governorate, g.Key.Urgency, Count = g.Count() })
            .ToListAsync(ct);

        var topNeeded = await needQuery
            .GroupBy(n => new { n.Governorate, n.Medicine!.BrandName })
            .Select(g => new { g.Key.Governorate, g.Key.BrandName, Count = g.Count() })
            .ToListAsync(ct);

        var listings = await listingQuery
            .GroupBy(l => l.Governorate)
            .Select(g => new { Governorate = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var blood = medicineId is not null
            ? []
            : await uow.Repository<BloodRequest>().Query()
                .Where(b => b.Status == BloodRequestStatus.Open)
                .GroupBy(b => b.Governorate)
                .Select(g => new { Governorate = g.Key, Count = g.Count() })
                .ToListAsync(ct);

        // Governorates are free text: merge spelling variants that differ only in case or spaces.
        static string Key(string g) => g.Trim().ToUpperInvariant();
        // The most used spelling is the one shown.
        var names = needs.Select(n => (n.Governorate, n.Count)).Concat(blood.Select(b => (b.Governorate, b.Count)))
            .Where(g => !string.IsNullOrWhiteSpace(g.Governorate))
            .GroupBy(g => Key(g.Governorate))
            .ToDictionary(g => g.Key, g => g
                .GroupBy(x => x.Governorate.Trim())
                .OrderByDescending(x => x.Sum(y => y.Count)).ThenBy(x => x.Key, StringComparer.Ordinal)
                .First().Key);

        var rows = names.Select(entry =>
        {
            int Needs(NeedUrgency u) => needs.Where(n => Key(n.Governorate) == entry.Key && n.Urgency == u).Sum(n => n.Count);
            var normal = Needs(NeedUrgency.Normal);
            var urgent = Needs(NeedUrgency.Urgent);
            var critical = Needs(NeedUrgency.Critical);
            var bloodCount = blood.Where(b => Key(b.Governorate) == entry.Key).Sum(b => b.Count);
            var supply = listings.Where(l => Key(l.Governorate) == entry.Key).Sum(l => l.Count);
            var top = topNeeded.Where(t => Key(t.Governorate) == entry.Key)
                .GroupBy(t => t.BrandName)
                .Select(g => (Name: g.Key, Count: g.Sum(x => x.Count)))
                .OrderByDescending(t => t.Count).ThenBy(t => t.Name)
                .Take(3).Select(t => t.Name).ToList();

            var demand = normal + 2 * urgent + 3 * critical + BloodWeight * bloodCount;
            return new GovernorateShortageDto(entry.Value, normal, urgent, critical, bloodCount, supply, demand, 0, top);
        }).ToList();

        var worst = rows.Select(Unmet).DefaultIfEmpty(0).Max();
        var result = rows
            .Select(r => r with { Intensity = worst == 0 ? 0 : Math.Round((double)Unmet(r) / worst, 2) })
            .OrderByDescending(r => r.Intensity).ThenByDescending(r => r.Demand).ThenBy(r => r.Governorate)
            .ToList();

        return new ShortageHeatmapDto(time.GetUtcNow().UtcDateTime, medicineId, result);
    }

    private static int Unmet(GovernorateShortageDto r) => Math.Max(0, r.Demand - r.AvailableListings);
}
