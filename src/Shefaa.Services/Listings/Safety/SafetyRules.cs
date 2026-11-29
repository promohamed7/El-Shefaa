using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Catalog;

namespace Shefaa.Services.Listings.Safety;

/// <summary>FR-011: a medicine must not be close to its expiry date.</summary>
public class ExpiryRule(SafetyOptions options, TimeProvider time) : IListingSafetyRule
{
    public Task<string?> CheckAsync(ListingSafetyContext context, CancellationToken ct = default)
    {
        if (context.ListingType != ListingType.Medicine) return Task.FromResult<string?>(null);

        if (context.ExpiryDate is null)
        {
            return Task.FromResult<string?>("A medicine listing needs an expiry date.");
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var earliest = today.AddDays(options.MinExpiryDays);

        return Task.FromResult<string?>(context.ExpiryDate <= earliest
            ? $"The medicine must expire more than {options.MinExpiryDays} days from today."
            : null);
    }
}

/// <summary>FR-012: a medicine with any banned active ingredient cannot be donated (D-03, D-08).</summary>
public class BannedSubstanceRule(ICatalogService catalog) : IListingSafetyRule
{
    public async Task<string?> CheckAsync(ListingSafetyContext context, CancellationToken ct = default)
    {
        if (context.ListingType != ListingType.Medicine || context.MedicineId is null) return null;

        var banned = await catalog.GetBannedIngredientNamesAsync(context.MedicineId.Value, ct);
        return banned.Count == 0
            ? null
            : $"This medicine contains a banned substance ({string.Join(", ", banned)}) and cannot be donated.";
    }
}

/// <summary>FR-013: a cold-chain medicine can only be handed over through a partner pharmacy.</summary>
public class ColdChainRule(IUnitOfWork uow) : IListingSafetyRule
{
    public async Task<string?> CheckAsync(ListingSafetyContext context, CancellationToken ct = default)
    {
        if (context.ListingType != ListingType.Medicine || context.MedicineId is null) return null;

        var isColdChain = await uow.Repository<Medicine>().Query()
            .AnyAsync(m => m.Id == context.MedicineId && m.IsColdChain, ct);

        return isColdChain && context.HandoverMethod != HandoverMethod.PartnerPharmacy
            ? "Cold-chain medicines can only be handed over through a partner pharmacy."
            : null;
    }
}

/// <summary>Partner handover needs a verified partner pharmacy (FR-013, FR-029).</summary>
public class PartnerRule(IUnitOfWork uow) : IListingSafetyRule
{
    public async Task<string?> CheckAsync(ListingSafetyContext context, CancellationToken ct = default)
    {
        if (context.HandoverMethod != HandoverMethod.PartnerPharmacy) return null;

        var partnerOk = await uow.Repository<PartnerProfile>().Query()
            .AnyAsync(p => p.Id == context.PartnerId && p.IsVerified && p.PartnerType == PartnerType.Pharmacy, ct);

        return partnerOk ? null : "Choose a verified partner pharmacy for this handover.";
    }
}