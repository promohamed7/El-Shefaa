using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Profiles;

/// <summary>Health profile, dependents and role-profile creation (BE1-10).</summary>
public interface IProfileService
{
    Task<HealthProfile> GetHealthProfileAsync(string userId, CancellationToken ct = default);

    Task<HealthProfile> UpdateHealthProfileAsync(string userId, UpdateHealthProfileRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<Dependent>> ListDependentsAsync(string userId, CancellationToken ct = default);

    Task<Dependent> AddDependentAsync(string userId, DependentRequest request, CancellationToken ct = default);

    Task UpdateDependentAsync(string userId, int dependentId, DependentRequest request, CancellationToken ct = default);

    Task DeleteDependentAsync(string userId, int dependentId, CancellationToken ct = default);

    Task<DoctorProfile> CreateDoctorProfileAsync(string userId, DoctorProfileRequest request, CancellationToken ct = default);

    Task<PartnerProfile> CreatePartnerProfileAsync(string userId, PartnerProfileRequest request, CancellationToken ct = default);
}

/// <inheritdoc />
public class ProfileService(IUnitOfWork uow) : IProfileService
{
    /// <inheritdoc />
    public async Task<HealthProfile> GetHealthProfileAsync(string userId, CancellationToken ct = default)
        => await GetOrCreateHealthProfileAsync(userId, ct);

    /// <inheritdoc />
    public async Task<HealthProfile> UpdateHealthProfileAsync(string userId, UpdateHealthProfileRequest request, CancellationToken ct = default)
    {
        var profile = await GetOrCreateHealthProfileAsync(userId, ct);
        profile.BloodType = request.BloodType;
        profile.ChronicConditions = InputSanitizer.Clean(request.ChronicConditions);
        profile.CurrentMedications = InputSanitizer.Clean(request.CurrentMedications);
        profile.IsPrivate = request.IsPrivate;

        await uow.SaveChangesAsync(ct);
        return profile;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Dependent>> ListDependentsAsync(string userId, CancellationToken ct = default)
        => await uow.Repository<Dependent>().Query()
            .Where(d => d.UserId == userId)
            .OrderBy(d => d.Name)
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task<Dependent> AddDependentAsync(string userId, DependentRequest request, CancellationToken ct = default)
    {
        var dependent = new Dependent
        {
            UserId = userId,
            Name = InputSanitizer.Clean(request.Name) ?? string.Empty,
        };

        await uow.Repository<Dependent>().AddAsync(dependent, ct);
        await uow.SaveChangesAsync(ct);
        return dependent;
    }

    /// <inheritdoc />
    public async Task UpdateDependentAsync(string userId, int dependentId, DependentRequest request, CancellationToken ct = default)
    {
        var dependent = await GetOwnedDependentAsync(userId, dependentId, ct);
        dependent.Name = InputSanitizer.Clean(request.Name) ?? string.Empty;
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task DeleteDependentAsync(string userId, int dependentId, CancellationToken ct = default)
    {
        var dependent = await GetOwnedDependentAsync(userId, dependentId, ct);
        uow.Repository<Dependent>().Remove(dependent);

        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Requests and consultations (BE2/BE3) reference dependents, so the delete can be blocked by a foreign key.
            throw new ConflictException("This dependent is linked to requests or consultations and cannot be removed.");
        }
    }

    /// <inheritdoc />
    public async Task<DoctorProfile> CreateDoctorProfileAsync(string userId, DoctorProfileRequest request, CancellationToken ct = default)
    {
        var repo = uow.Repository<DoctorProfile>();
        if (await repo.Query().AnyAsync(p => p.UserId == userId, ct))
        {
            throw new ConflictException("A doctor profile already exists for this account.");
        }

        var profile = new DoctorProfile
        {
            UserId = userId,
            Specialty = InputSanitizer.Clean(request.Specialty) ?? string.Empty,
            ExperienceYears = request.ExperienceYears,
            IsVerified = false,
        };

        await repo.AddAsync(profile, ct);
        await uow.SaveChangesAsync(ct);
        return profile;
    }

    /// <inheritdoc />
    public async Task<PartnerProfile> CreatePartnerProfileAsync(string userId, PartnerProfileRequest request, CancellationToken ct = default)
    {
        var repo = uow.Repository<PartnerProfile>();
        if (await repo.Query().AnyAsync(p => p.UserId == userId, ct))
        {
            throw new ConflictException("A partner profile already exists for this account.");
        }

        var profile = new PartnerProfile
        {
            UserId = userId,
            PartnerType = request.PartnerType,
            Name = InputSanitizer.Clean(request.Name) ?? string.Empty,
            LocationLat = request.LocationLat,
            LocationLng = request.LocationLng,
            IsVerified = false,
        };

        await repo.AddAsync(profile, ct);
        await uow.SaveChangesAsync(ct);
        return profile;
    }

    private async Task<HealthProfile> GetOrCreateHealthProfileAsync(string userId, CancellationToken ct)
    {
        var repo = uow.Repository<HealthProfile>();
        var profile = await repo.Query().FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is not null)
        {
            return profile;
        }

        profile = new HealthProfile { UserId = userId };
        await repo.AddAsync(profile, ct);
        await uow.SaveChangesAsync(ct);
        return profile;
    }

    private async Task<Dependent> GetOwnedDependentAsync(string userId, int dependentId, CancellationToken ct)
    {
        var dependent = await uow.Repository<Dependent>().GetByIdAsync(dependentId, ct);

        // Same response for "missing" and "not yours", so ids cannot be probed.
        if (dependent is null || dependent.UserId != userId)
        {
            throw new NotFoundException("Dependent not found.");
        }

        return dependent;
    }
}
