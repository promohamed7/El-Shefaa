namespace Shefaa.Services.Contracts;

/// <summary>Demand and supply in one governorate (BE3-10, FR-052).</summary>
/// <param name="Governorate">Governorate name as users entered it (trimmed).</param>
/// <param name="NormalNeeds">Active medicine needs with Normal urgency.</param>
/// <param name="UrgentNeeds">Active medicine needs with Urgent urgency.</param>
/// <param name="CriticalNeeds">Active medicine needs with Critical urgency.</param>
/// <param name="OpenBloodRequests">Open blood requests.</param>
/// <param name="AvailableListings">Medicine listings available for donation (the supply).</param>
/// <param name="Demand">Weighted demand: needs count 1, 2 or 3 by urgency, blood requests count 3.</param>
/// <param name="Intensity">0–1 for the map colour: unmet demand (demand minus supply) relative to the worst governorate.</param>
/// <param name="TopMedicines">Most needed medicines in this governorate, up to three.</param>
public record GovernorateShortageDto(
    string Governorate,
    int NormalNeeds,
    int UrgentNeeds,
    int CriticalNeeds,
    int OpenBloodRequests,
    int AvailableListings,
    int Demand,
    double Intensity,
    IReadOnlyList<string> TopMedicines);

/// <summary>The shortage heatmap: one row per governorate with demand, worst first.</summary>
public record ShortageHeatmapDto(DateTime GeneratedAt, int? MedicineId, IReadOnlyList<GovernorateShortageDto> Governorates);
