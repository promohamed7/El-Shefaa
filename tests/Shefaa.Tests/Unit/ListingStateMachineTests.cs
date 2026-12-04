using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Listings.State;
using Xunit;

namespace Shefaa.Tests.Unit;

public class ListingStateMachineTests
{
    public static TheoryData<ListingStatus, ListingStatus> Allowed => new()
    {
        { ListingStatus.Available, ListingStatus.Requested },
        { ListingStatus.Available, ListingStatus.Paused },
        { ListingStatus.Available, ListingStatus.Cancelled },
        { ListingStatus.Available, ListingStatus.Expired },
        { ListingStatus.Requested, ListingStatus.Reserved },
        { ListingStatus.Requested, ListingStatus.Available },
        { ListingStatus.Requested, ListingStatus.Cancelled },
        { ListingStatus.Requested, ListingStatus.Expired },
        { ListingStatus.Reserved, ListingStatus.AwaitingVerification },
        { ListingStatus.Reserved, ListingStatus.Completed },
        { ListingStatus.Reserved, ListingStatus.Available },
        { ListingStatus.Reserved, ListingStatus.Cancelled },
        { ListingStatus.AwaitingVerification, ListingStatus.Completed },
        { ListingStatus.AwaitingVerification, ListingStatus.Reserved },
        { ListingStatus.AwaitingVerification, ListingStatus.Cancelled },
        { ListingStatus.Paused, ListingStatus.Available },
        { ListingStatus.Paused, ListingStatus.Cancelled },
        { ListingStatus.Paused, ListingStatus.Expired },
    };

    public static TheoryData<ListingStatus, ListingStatus> Forbidden => new()
    {
        { ListingStatus.Available, ListingStatus.Completed },
        { ListingStatus.Available, ListingStatus.Reserved },
        { ListingStatus.Available, ListingStatus.AwaitingVerification },
        { ListingStatus.Requested, ListingStatus.Completed },
        { ListingStatus.Requested, ListingStatus.Paused },
        { ListingStatus.Reserved, ListingStatus.Paused },
        { ListingStatus.AwaitingVerification, ListingStatus.Available },
        { ListingStatus.Paused, ListingStatus.Requested },
        { ListingStatus.Paused, ListingStatus.Reserved },
        { ListingStatus.Completed, ListingStatus.Available },
        { ListingStatus.Cancelled, ListingStatus.Available },
        { ListingStatus.Expired, ListingStatus.Available },
    };

    [Theory]
    [MemberData(nameof(Allowed))]
    public void AllowedTransition_IsAccepted(ListingStatus from, ListingStatus to)
    {
        Assert.True(ListingStateMachine.For(from).CanMoveTo(to));
        ListingStateMachine.EnsureCanTransition(from, to);
    }

    [Theory]
    [MemberData(nameof(Forbidden))]
    public void ForbiddenTransition_ThrowsConflict(ListingStatus from, ListingStatus to)
    {
        Assert.False(ListingStateMachine.For(from).CanMoveTo(to));
        Assert.Throws<ConflictException>(() => ListingStateMachine.EnsureCanTransition(from, to));
    }

    [Fact]
    public void NoStatusCanMoveToItself()
    {
        foreach (var status in Enum.GetValues<ListingStatus>())
        {
            Assert.False(ListingStateMachine.For(status).CanMoveTo(status));
        }
    }

    [Theory]
    [InlineData(ListingStatus.Completed)]
    [InlineData(ListingStatus.Cancelled)]
    [InlineData(ListingStatus.Expired)]
    public void FinalStates_HaveNothingAfterThem(ListingStatus status)
    {
        Assert.Empty(ListingStateMachine.For(status).Next);
    }

    [Fact]
    public void OnlyAvailableAndPausedListings_CanBeEdited()
    {
        foreach (var status in Enum.GetValues<ListingStatus>())
        {
            var expected = status is ListingStatus.Available or ListingStatus.Paused;
            Assert.Equal(expected, ListingStateMachine.For(status).CanEdit);
        }
    }

    [Fact]
    public void OnlyAvailableListings_AppearInSearch()
    {
        foreach (var status in Enum.GetValues<ListingStatus>())
        {
            Assert.Equal(status == ListingStatus.Available, ListingStateMachine.For(status).IsVisibleInSearch);
        }
    }

    [Fact]
    public void Transition_ToReserved_SetsReservedAt()
    {
        var listing = new DonationListing { Status = ListingStatus.Requested };
        var before = DateTime.UtcNow;

        ListingStateMachine.Transition(listing, ListingStatus.Reserved);

        Assert.Equal(ListingStatus.Reserved, listing.Status);
        Assert.NotNull(listing.ReservedAt);
        Assert.True(listing.ReservedAt >= before);
    }

    [Fact]
    public void Transition_BackFromVerificationToReserved_KeepsOriginalReservedAt()
    {
        var reservedAt = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var listing = new DonationListing { Status = ListingStatus.AwaitingVerification, ReservedAt = reservedAt };

        ListingStateMachine.Transition(listing, ListingStatus.Reserved);

        Assert.Equal(reservedAt, listing.ReservedAt);
    }

    [Fact]
    public void Transition_BackToAvailable_ClearsReservationAndHandoverCode()
    {
        var listing = new DonationListing
        {
            Status = ListingStatus.Reserved,
            ReservedAt = DateTime.UtcNow,
            HandoverCode = "1234",
            HandoverFailedAttempts = 3,
        };

        ListingStateMachine.Transition(listing, ListingStatus.Available);

        Assert.Equal(ListingStatus.Available, listing.Status);
        Assert.Null(listing.ReservedAt);
        Assert.Null(listing.HandoverCode);
        Assert.Equal(0, listing.HandoverFailedAttempts);
    }

    [Fact]
    public void Transition_Forbidden_LeavesTheListingUnchanged()
    {
        var listing = new DonationListing { Status = ListingStatus.Completed };

        Assert.Throws<ConflictException>(() => ListingStateMachine.Transition(listing, ListingStatus.Available));

        Assert.Equal(ListingStatus.Completed, listing.Status);
    }
}