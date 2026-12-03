namespace Shefaa.Core.Constants;

/// <summary>
/// Medical specialties a question can be routed to (BE3-01). The doctor queue matches
/// <c>DoctorProfile.Specialty</c> against these names, so doctors should pick one of them.
/// </summary>
public static class Specialties
{
    public const string GeneralPractice = "General Practice";
    public const string InternalMedicine = "Internal Medicine";
    public const string Pediatrics = "Pediatrics";
    public const string Cardiology = "Cardiology";
    public const string Dermatology = "Dermatology";
    public const string Gynecology = "Gynecology";
    public const string Orthopedics = "Orthopedics";
    public const string Ent = "ENT";
    public const string Ophthalmology = "Ophthalmology";
    public const string Neurology = "Neurology";
    public const string Psychiatry = "Psychiatry";
    public const string Dentistry = "Dentistry";
    public const string Urology = "Urology";
    public const string Endocrinology = "Endocrinology";
    public const string Gastroenterology = "Gastroenterology";
    public const string Pulmonology = "Pulmonology";

    /// <summary>Every supported specialty, in display order.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        GeneralPractice, InternalMedicine, Pediatrics, Cardiology, Dermatology, Gynecology, Orthopedics, Ent,
        Ophthalmology, Neurology, Psychiatry, Dentistry, Urology, Endocrinology, Gastroenterology, Pulmonology,
    ];

    /// <summary>Returns the canonical name for <paramref name="name"/> (case-insensitive), or null when it is not supported.</summary>
    public static string? Normalize(string? name) =>
        All.FirstOrDefault(s => string.Equals(s, name?.Trim(), StringComparison.OrdinalIgnoreCase));
}
