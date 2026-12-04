using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;

namespace Shefaa.Services.Listings.State;

/// <summary>One listing state: where it may go next and what the donor may do in it (State pattern, BE2-04).</summary>
public abstract class ListingState
{
    public abstract ListingStatus Status { get; }

    /// <summary>States this one may move to.</summary>
    public abstract IReadOnlyCollection<ListingStatus> Next { get; }

    /// <summary>The donor may edit the listing's details.</summary>
    public virtual bool CanEdit => false;

    /// <summary>The listing appears in public search results.</summary>
    public virtual bool IsVisibleInSearch => false;

    public bool CanMoveTo(ListingStatus target) => Next.Contains(target);
}

internal sealed class AvailableState : ListingState
{
    public override ListingStatus Status => ListingStatus.Available;
    public override IReadOnlyCollection<ListingStatus> Next =>
        [ListingStatus.Requested, ListingStatus.Paused, ListingStatus.Cancelled, ListingStatus.Expired];
    public override bool CanEdit => true;
    public override bool IsVisibleInSearch => true;
}

internal sealed class RequestedState : ListingState
{
    public override ListingStatus Status => ListingStatus.Requested;
    public override IReadOnlyCollection<ListingStatus> Next =>
        [ListingStatus.Reserved, ListingStatus.Available, ListingStatus.Cancelled, ListingStatus.Expired];
}

internal sealed class ReservedState : ListingState
{
    public override ListingStatus Status => ListingStatus.Reserved;
    public override IReadOnlyCollection<ListingStatus> Next =>
        [ListingStatus.AwaitingVerification, ListingStatus.Completed, ListingStatus.Available, ListingStatus.Cancelled];
}

internal sealed class AwaitingVerificationState : ListingState
{
    public override ListingStatus Status => ListingStatus.AwaitingVerification;
    public override IReadOnlyCollection<ListingStatus> Next =>
        [ListingStatus.Completed, ListingStatus.Reserved, ListingStatus.Cancelled];
}

internal sealed class PausedState : ListingState
{
    public override ListingStatus Status => ListingStatus.Paused;
    public override IReadOnlyCollection<ListingStatus> Next =>
        [ListingStatus.Available, ListingStatus.Cancelled, ListingStatus.Expired];
    public override bool CanEdit => true;
}

/// <summary>Completed, Cancelled and Expired are final: nothing can follow them.</summary>
internal sealed class FinalState(ListingStatus status) : ListingState
{
    public override ListingStatus Status => status;
    public override IReadOnlyCollection<ListingStatus> Next => [];
}

/// <summary>
/// The only place that decides how a listing may change state (FR-024, FR-016). Other tasks (requests, accept,
/// handover, expiry jobs) call <see cref="Transition"/> instead of setting Status themselves.
/// </summary>
public static class ListingStateMachine
{
    private static readonly Dictionary<ListingStatus, ListingState> States = new ListingState[]
    {
        new AvailableState(),
        new RequestedState(),
        new ReservedState(),
        new AwaitingVerificationState(),
        new PausedState(),
        new FinalState(ListingStatus.Completed),
        new FinalState(ListingStatus.Cancelled),
        new FinalState(ListingStatus.Expired),
    }.ToDictionary(s => s.Status);

    public static ListingState For(ListingStatus status) => States[status];

    /// <summary>Throws <see cref="ConflictException"/> (HTTP 409) when the change is not allowed.</summary>
    public static void EnsureCanTransition(ListingStatus from, ListingStatus to)
    {
        if (!For(from).CanMoveTo(to))
        {
            throw new ConflictException($"A listing cannot change from {from} to {to}.");
        }
    }

    /// <summary>Moves the listing to <paramref name="target"/> and keeps ReservedAt in step. Does not save.</summary>
    public static void Transition(DonationListing listing, ListingStatus target)
    {
        EnsureCanTransition(listing.Status, target);

        if (target == ListingStatus.Reserved && listing.Status != ListingStatus.AwaitingVerification)
        {
            listing.ReservedAt = DateTime.UtcNow;
        }
        else if (target == ListingStatus.Available)
        {
            listing.ReservedAt = null;
            listing.HandoverCode = null;
            listing.HandoverFailedAttempts = 0;
        }

        listing.Status = target;
    }
}