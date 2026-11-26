using Microsoft.AspNetCore.Identity;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;

namespace Shefaa.Services.Impact;

/// <summary>Public counters shown on the landing page (BE1-15).</summary>
/// <param name="DonorSeekers">Accounts with the DonorSeeker role.</param>
/// <param name="VerifiedDoctors">Doctors whose verification was approved (they hold the Doctor role).</param>
/// <param name="VerifiedPartners">Partners whose verification was approved (they hold the Partner role).</param>
public record ImpactStats(int DonorSeekers, int VerifiedDoctors, int VerifiedPartners);

/// <summary>Computes the public impact statistics (BE1-15).</summary>
public interface IImpactService
{
    Task<ImpactStats> GetAsync(CancellationToken ct = default);
}

/// <inheritdoc />
public class ImpactService(UserManager<ApplicationUser> users) : IImpactService
{
    /// <inheritdoc />
    public async Task<ImpactStats> GetAsync(CancellationToken ct = default)
    {
        // Role membership is granted only after approval, so role counts are the verified counts.
        var donors = await users.GetUsersInRoleAsync(Roles.DonorSeeker);
        var doctors = await users.GetUsersInRoleAsync(Roles.Doctor);
        var partners = await users.GetUsersInRoleAsync(Roles.Partner);

        return new ImpactStats(donors.Count, doctors.Count, partners.Count);
    }
}
