using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;

namespace Shefaa.Services.Common;

/// <summary>Looks up display names for a set of user ids in one query (BE3).</summary>
public static class UserNames
{
    /// <summary>Maps each id to the user's full name (empty when not set). Unknown ids are left out.</summary>
    public static async Task<IReadOnlyDictionary<string, string>> LoadAsync(
        UserManager<ApplicationUser> users, IEnumerable<string> ids, CancellationToken ct)
    {
        var distinct = ids.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
        if (distinct.Count == 0)
        {
            return new Dictionary<string, string>();
        }

        return await users.Users
            .Where(u => distinct.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName ?? string.Empty, ct);
    }
}
