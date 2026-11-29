using Shefaa.Services.Common;

namespace Shefaa.Services.Listings.Safety;

/// <summary>Runs every safety rule on a listing and rejects it with all the problems found (BE2-03).</summary>
public interface IListingSafetyService
{
    /// <summary>Throws <see cref="BusinessRuleException"/> (HTTP 400) when any rule fails.</summary>
    Task EnsureSafeAsync(ListingSafetyContext context, CancellationToken ct = default);
}

/// <inheritdoc />
public class ListingSafetyService(IEnumerable<IListingSafetyRule> rules) : IListingSafetyService
{
    /// <inheritdoc />
    public async Task EnsureSafeAsync(ListingSafetyContext context, CancellationToken ct = default)
    {
        var problems = new List<string>();

        // One at a time: the rules share one database context, which cannot run two queries at once.
        foreach (var rule in rules)
        {
            var problem = await rule.CheckAsync(context, ct);
            if (problem is not null) problems.Add(problem);
        }

        if (problems.Count > 0)
        {
            throw new BusinessRuleException(string.Join(" ", problems));
        }
    }
}