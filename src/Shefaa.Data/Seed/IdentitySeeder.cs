using Microsoft.AspNetCore.Identity;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;

namespace Shefaa.Data.Seed;

/// <summary>Creates the four roles (FR-002) and an optional first admin account from configuration.</summary>
public static class IdentitySeeder
{
    /// <summary>Seeds roles and, when both values are supplied, the admin account. Safe to run on every start.</summary>
    public static async Task SeedAsync(
        RoleManager<IdentityRole> roles,
        UserManager<ApplicationUser> users,
        string? adminEmail,
        string? adminPassword)
    {
        foreach (var role in new[] { Roles.DonorSeeker, Roles.Doctor, Roles.Partner, Roles.Admin })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                await roles.CreateAsync(new IdentityRole(role));
            }
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        if (await users.FindByEmailAsync(adminEmail) is not null)
        {
            return;
        }

        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            FullName = "Platform Admin",
        };

        var created = await users.CreateAsync(admin, adminPassword);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", created.Errors.Select(e => e.Description)));
        }

        await users.AddToRoleAsync(admin, Roles.Admin);
    }
}
