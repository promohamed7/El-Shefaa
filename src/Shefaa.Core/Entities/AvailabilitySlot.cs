namespace Shefaa.Core.Entities;

/// <summary>AvailabilitySlot: a time a verified doctor offers for a consultation session (BE3-04). Times are UTC.</summary>
public class AvailabilitySlot : IEntity
{
    public int Id { get; set; }

    /// <summary>Doctor (ApplicationUser.Id).</summary>
    public string DoctorId { get; set; } = string.Empty;

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    /// <summary>True while a booked session holds the slot. Also a concurrency token, so two patients cannot book it at once.</summary>
    public bool IsBooked { get; set; }

    public DateTime CreatedAt { get; set; }
}
