namespace Shefaa.Core.Constants;

/// <summary>
/// The eight ABO/Rh blood types and who can give red cells to whom (BE3-06). The one list of blood types used by the
/// whole platform (BE1's validation reads <see cref="All"/>).
/// </summary>
public static class BloodGroups
{
    /// <summary>Recipient types each donor type can give to (standard red-cell compatibility).</summary>
    private static readonly Dictionary<string, string[]> CanGiveTo = new()
    {
        ["O-"] = ["O-", "O+", "A-", "A+", "B-", "B+", "AB-", "AB+"],
        ["O+"] = ["O+", "A+", "B+", "AB+"],
        ["A-"] = ["A-", "A+", "AB-", "AB+"],
        ["A+"] = ["A+", "AB+"],
        ["B-"] = ["B-", "B+", "AB-", "AB+"],
        ["B+"] = ["B+", "AB+"],
        ["AB-"] = ["AB-", "AB+"],
        ["AB+"] = ["AB+"],
    };

    /// <summary>A+, A-, B+, B-, AB+, AB-, O+, O-.</summary>
    public static readonly IReadOnlyList<string> All = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];

    public static bool IsValid(string? type) => type is not null && CanGiveTo.ContainsKey(type);

    /// <summary>True when a donor of <paramref name="donorType"/> can give to a recipient of <paramref name="recipientType"/>.</summary>
    public static bool CanDonate(string donorType, string recipientType) =>
        CanGiveTo.TryGetValue(donorType, out var recipients) && recipients.Contains(recipientType);

    /// <summary>Donor types a recipient of <paramref name="recipientType"/> can receive from.</summary>
    public static IReadOnlyList<string> DonorsFor(string recipientType) =>
        CanGiveTo.Where(kv => kv.Value.Contains(recipientType)).Select(kv => kv.Key).ToList();
}
