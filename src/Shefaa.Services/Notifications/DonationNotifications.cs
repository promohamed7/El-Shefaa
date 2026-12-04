using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Notifications;

/// <summary>A pending request on a listing, captured before the donor accepts one of them.</summary>
public record PendingRequestRef(int RequestId, string SeekerId);

/// <summary>
/// Notifications for BE2's donation flow (BE3-02). BE2's services stay unchanged: the API calls these methods after a
/// request is created, accepted or declined.
/// </summary>
public interface IDonationNotifications
{
    /// <summary>Tells the donor a new request arrived on their listing.</summary>
    Task RequestCreatedAsync(int requestId, CancellationToken ct = default);

    /// <summary>The pending requests on the same listing as <paramref name="requestId"/>. Call it before accepting.</summary>
    Task<IReadOnlyList<PendingRequestRef>> PendingOnSameListingAsync(int requestId, CancellationToken ct = default);

    /// <summary>Tells the accepted seeker to open the chat, and the seekers declined by the acceptance that the item is reserved.</summary>
    Task RequestAcceptedAsync(int requestId, IReadOnlyList<PendingRequestRef> pendingBefore, CancellationToken ct = default);

    /// <summary>Tells the seeker their request was declined.</summary>
    Task RequestDeclinedAsync(int requestId, CancellationToken ct = default);
}

/// <inheritdoc />
public class DonationNotifications(IUnitOfWork uow, INotificationService notifications) : IDonationNotifications
{
    /// <inheritdoc />
    public async Task RequestCreatedAsync(int requestId, CancellationToken ct = default)
    {
        var info = await LoadAsync(requestId, ct);
        if (info is null) return;

        await notifications.NotifyAsync(new NotificationMessage(
            info.DonorId,
            NotificationType.RequestReceived,
            "New request on your donation",
            $"Someone asked for {info.ItemName} (quantity {info.Quantity}). Review the request.",
            $"/listings/{info.ListingId}/requests"), ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PendingRequestRef>> PendingOnSameListingAsync(int requestId, CancellationToken ct = default)
    {
        var listingId = await uow.Repository<DonationRequest>().Query()
            .Where(r => r.Id == requestId)
            .Select(r => (int?)r.ListingId)
            .FirstOrDefaultAsync(ct);

        if (listingId is null) return [];

        return await uow.Repository<DonationRequest>().Query()
            .Where(r => r.ListingId == listingId && r.Status == RequestStatus.Pending)
            .Select(r => new PendingRequestRef(r.Id, r.SeekerId))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task RequestAcceptedAsync(int requestId, IReadOnlyList<PendingRequestRef> pendingBefore, CancellationToken ct = default)
    {
        var info = await LoadAsync(requestId, ct);
        if (info is null) return;

        var messages = new List<NotificationMessage>
        {
            new(info.SeekerId,
                NotificationType.RequestAccepted,
                "Your request was accepted",
                $"The donor accepted your request for {info.ItemName}. Open the chat to arrange the handover.",
                $"/requests/{requestId}"),
        };

        var declinedIds = pendingBefore.Where(p => p.RequestId != requestId).Select(p => p.RequestId).ToList();
        var nowDeclined = await uow.Repository<DonationRequest>().Query()
            .Where(r => declinedIds.Contains(r.Id) && r.Status == RequestStatus.Declined)
            .Select(r => new { r.Id, r.SeekerId })
            .ToListAsync(ct);

        messages.AddRange(nowDeclined.Select(r => new NotificationMessage(
            r.SeekerId,
            NotificationType.RequestDeclined,
            "Item reserved for someone else",
            $"{info.ItemName} was reserved for another request. You can request a similar listing or post a Medicine Needed request.",
            $"/requests/{r.Id}")));

        await notifications.NotifyManyAsync(messages, ct);
    }

    /// <inheritdoc />
    public async Task RequestDeclinedAsync(int requestId, CancellationToken ct = default)
    {
        var info = await LoadAsync(requestId, ct);
        if (info is null) return;

        await notifications.NotifyAsync(new NotificationMessage(
            info.SeekerId,
            NotificationType.RequestDeclined,
            "Your request was declined",
            $"The donor declined your request for {info.ItemName}. You can search for another listing.",
            $"/requests/{requestId}"), ct);
    }

    private sealed record RequestInfo(int ListingId, string DonorId, string SeekerId, string ItemName, int Quantity);

    private Task<RequestInfo?> LoadAsync(int requestId, CancellationToken ct) =>
        uow.Repository<DonationRequest>().Query()
            .Where(r => r.Id == requestId)
            .Select(r => new RequestInfo(
                r.ListingId,
                r.Listing!.DonorId,
                r.SeekerId,
                r.Listing.Medicine != null ? r.Listing.Medicine.BrandName : r.Listing.EquipmentType!.Name,
                r.Quantity))
            .FirstOrDefaultAsync(ct);
}
