using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings.State;
using Shefaa.Services.Needs;
using Shefaa.Services.Notifications;

namespace Shefaa.Services.Jobs;

/// <summary>Timings of the background jobs. Defaults are our assumption; confirm with the team.</summary>
public class JobOptions
{
    /// <summary>A reservation with no handover for this long is released (FR-028).</summary>
    public int ReservationHours { get; set; } = 48;

    /// <summary>Donors are reminded this many days before their medicine expires.</summary>
    public int[] ExpiryReminderDays { get; set; } = [14, 3];

    /// <summary>An answered question with no new answer for this many days is closed.</summary>
    public int ArchiveAnsweredAfterDays { get; set; } = 14;
}

/// <summary>
/// The background jobs of BE3-08. They are plain services with no Hangfire dependency, so they are unit-testable;
/// the API schedules them with Hangfire (<c>Program.cs</c>). Each job is safe to run twice.
/// </summary>
public interface IMaintenanceJobs
{
    /// <summary>Daily: reminds donors whose listed medicine expires in exactly 14 or 3 days. Returns how many were reminded.</summary>
    Task<int> SendExpiryRemindersAsync(CancellationToken ct = default);

    /// <summary>
    /// Daily: moves listings whose medicine has expired to Expired through BE2's state machine, declines their pending
    /// requests, and closes answered questions that went quiet. Returns how many listings expired.
    /// </summary>
    Task<int> ArchiveExpiredAsync(CancellationToken ct = default);

    /// <summary>Every 15 minutes: releases reservations older than the limit, so the item is available again. Returns how many.</summary>
    Task<int> ReleaseStaleReservationsAsync(CancellationToken ct = default);

    /// <summary>After a listing is created: tells the seekers whose "Medicine Needed" request it answers (BE2-13). Returns how many.</summary>
    Task<int> NotifyMatchingNeedsAsync(int listingId, CancellationToken ct = default);
}

/// <inheritdoc />
public class MaintenanceJobs(
    IUnitOfWork uow,
    INeedService needs,
    INotificationService notifications,
    JobOptions options,
    TimeProvider time,
    ILogger<MaintenanceJobs> logger) : IMaintenanceJobs
{
    private static readonly ListingStatus[] OpenStatuses = [ListingStatus.Available, ListingStatus.Requested, ListingStatus.Paused];

    /// <inheritdoc />
    public async Task<int> SendExpiryRemindersAsync(CancellationToken ct = default)
    {
        var today = Today();
        var dates = options.ExpiryReminderDays.Select(d => today.AddDays(d)).ToList();

        var listings = await uow.Repository<DonationListing>().Query()
            .Where(l => l.ExpiryDate != null && dates.Contains(l.ExpiryDate.Value) && OpenStatuses.Contains(l.Status))
            .Select(l => new { l.Id, l.DonorId, l.ExpiryDate, Name = l.Medicine!.BrandName })
            .ToListAsync(ct);

        await notifications.NotifyManyAsync(listings.Select(l => new NotificationMessage(
            l.DonorId,
            NotificationType.ListingExpiring,
            "Your donated medicine expires soon",
            $"{l.Name} expires on {l.ExpiryDate:yyyy-MM-dd} ({l.ExpiryDate!.Value.DayNumber - today.DayNumber} days). It will be removed from search when it expires.",
            $"/listings/{l.Id}")).ToList(), ct);

        logger.LogInformation("Expiry reminders sent: {Count}", listings.Count);
        return listings.Count;
    }

    /// <inheritdoc />
    public async Task<int> ArchiveExpiredAsync(CancellationToken ct = default)
    {
        var today = Today();
        var now = time.GetUtcNow().UtcDateTime;

        var expired = await uow.Repository<DonationListing>().Query()
            .Include(l => l.Medicine)
            .Where(l => l.ExpiryDate != null && l.ExpiryDate < today && OpenStatuses.Contains(l.Status))
            .ToListAsync(ct);

        var expiredIds = expired.Select(l => l.Id).ToList();
        var pending = await uow.Repository<DonationRequest>().Query()
            .Where(r => expiredIds.Contains(r.ListingId) && r.Status == RequestStatus.Pending)
            .ToListAsync(ct);

        var messages = new List<NotificationMessage>();
        foreach (var listing in expired)
        {
            ListingStateMachine.Transition(listing, ListingStatus.Expired);
            messages.Add(new NotificationMessage(
                listing.DonorId,
                NotificationType.ListingExpired,
                "Donation expired",
                $"{listing.Medicine?.BrandName} passed its expiry date and was removed from search. Please dispose of it safely.",
                $"/listings/{listing.Id}"));
        }

        foreach (var request in pending)
        {
            request.Status = RequestStatus.Declined;
            messages.Add(new NotificationMessage(
                request.SeekerId,
                NotificationType.RequestDeclined,
                "Request closed: medicine expired",
                "The medicine you requested passed its expiry date, so your request was closed.",
                $"/requests/{request.Id}"));
        }

        // Answered questions with no new answer for a while are closed (archived).
        var quietSince = now.AddDays(-options.ArchiveAnsweredAfterDays);
        var quiet = await uow.Repository<Consultation>().Query()
            .Where(c => c.Kind == ConsultationKind.Question
                        && c.Status == ConsultationStatus.Answered
                        && c.Answers.Max(a => a.CreatedAt) < quietSince)
            .ToListAsync(ct);
        foreach (var consultation in quiet)
        {
            consultation.Status = ConsultationStatus.Closed;
            consultation.ClosedAt = now;
        }

        await uow.SaveChangesAsync(ct);
        await notifications.NotifyManyAsync(messages, ct);

        logger.LogInformation("Archived {Listings} expired listings, {Requests} requests and {Questions} quiet questions.",
            expired.Count, pending.Count, quiet.Count);
        return expired.Count;
    }

    /// <inheritdoc />
    public async Task<int> ReleaseStaleReservationsAsync(CancellationToken ct = default)
    {
        var cutoff = time.GetUtcNow().UtcDateTime.AddHours(-options.ReservationHours);

        var stale = await uow.Repository<DonationListing>().Query()
            .Include(l => l.Medicine)
            .Include(l => l.EquipmentType)
            .Where(l => l.Status == ListingStatus.Reserved && l.ReservedAt != null && l.ReservedAt < cutoff)
            .ToListAsync(ct);

        var staleIds = stale.Select(l => l.Id).ToList();
        var accepted = await uow.Repository<DonationRequest>().Query()
            .Where(r => staleIds.Contains(r.ListingId) && r.Status == RequestStatus.Accepted)
            .ToListAsync(ct);

        var messages = new List<NotificationMessage>();
        foreach (var listing in stale)
        {
            // BE2's state machine clears ReservedAt and the handover code.
            ListingStateMachine.Transition(listing, ListingStatus.Available);
            var item = listing.Medicine?.BrandName ?? listing.EquipmentType?.Name;

            messages.Add(new NotificationMessage(
                listing.DonorId,
                NotificationType.ReservationReleased,
                "Reservation released",
                $"{item} was reserved for {options.ReservationHours} hours without a handover, so it is available again.",
                $"/listings/{listing.Id}"));

            foreach (var request in accepted.Where(r => r.ListingId == listing.Id))
            {
                // Declined closes the chat (BE2-10 only opens chats of accepted requests).
                request.Status = RequestStatus.Declined;
                messages.Add(new NotificationMessage(
                    request.SeekerId,
                    NotificationType.ReservationReleased,
                    "Reservation expired",
                    $"The handover of {item} did not happen within {options.ReservationHours} hours, so the reservation was released.",
                    $"/requests/{request.Id}"));
            }
        }

        await uow.SaveChangesAsync(ct);
        await notifications.NotifyManyAsync(messages, ct);

        logger.LogInformation("Released {Count} stale reservations.", stale.Count);
        return stale.Count;
    }

    /// <inheritdoc />
    public async Task<int> NotifyMatchingNeedsAsync(int listingId, CancellationToken ct = default)
    {
        var listing = await uow.Repository<DonationListing>().Query()
            .Where(l => l.Id == listingId)
            .Select(l => new { l.Status, l.District, l.Governorate, Name = l.Medicine != null ? l.Medicine.BrandName : null })
            .FirstOrDefaultAsync(ct);

        // Only a medicine listing that is still available is worth an alert.
        if (listing?.Name is null || listing.Status != ListingStatus.Available)
        {
            return 0;
        }

        var matches = await needs.FindMatchesForListingAsync(listingId, ct);

        await notifications.NotifyManyAsync(matches.Select(m => new NotificationMessage(
            m.SeekerId,
            NotificationType.MedicineAvailable,
            "The medicine you need is available",
            $"{listing.Name} was just donated in {listing.District}, {listing.Governorate}. Request it before someone else does.",
            $"/listings/{listingId}",
            m.Urgency == NeedUrgency.Critical)).ToList(), ct);

        return matches.Count;
    }

    private DateOnly Today() => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
}
