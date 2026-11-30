namespace Shefaa.Core.Enums;

/// <summary>Donation request state (FR-025, UC-006, D-05). Withdrawn: the seeker took the request back.</summary>
public enum RequestStatus
{
    Pending,
    Accepted,
    Declined,
    Withdrawn
}