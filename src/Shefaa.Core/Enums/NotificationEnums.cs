namespace Shefaa.Core.Enums;

/// <summary>What a notification is about (BE3-02). The client picks the icon and the screen to open from it.</summary>
public enum NotificationType
{
    General,
    RequestReceived,
    RequestAccepted,
    RequestDeclined,
    ConsultationAnswered,
    SessionBooked,
    SessionCancelled,
    SessionCompleted,
    BloodRequestNearby,
    BloodResponseReceived,
    MedicineAvailable,
    ListingExpiring,
    ListingExpired,
    ReservationReleased
}
