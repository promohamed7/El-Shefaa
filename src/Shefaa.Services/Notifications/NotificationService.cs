using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Notifications;

/// <summary>
/// Pushes a saved notification to the user's open browser tabs. The API implements it with the SignalR
/// notification hub; tests and background jobs without a hub can use <see cref="NullNotificationPusher"/>.
/// </summary>
public interface INotificationPusher
{
    Task PushAsync(string userId, NotificationDto notification, CancellationToken ct = default);
}

/// <summary>Pusher that does nothing. Used where no real-time connection exists.</summary>
public class NullNotificationPusher : INotificationPusher
{
    /// <inheritdoc />
    public Task PushAsync(string userId, NotificationDto notification, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// The notification system other modules call for their events (BE3-02). Every notification is saved first, so it
/// is never lost, and then delivered through the channels (in-app real time, email, SMS; BE3-07).
/// </summary>
public interface INotificationService
{
    /// <summary>Saves and delivers one notification. Delivery errors are logged and never fail the caller.</summary>
    Task<NotificationDto> NotifyAsync(NotificationMessage message, CancellationToken ct = default);

    /// <summary>Saves and delivers several notifications with one database save.</summary>
    Task NotifyManyAsync(IReadOnlyCollection<NotificationMessage> messages, CancellationToken ct = default);

    /// <summary>The user's notifications, newest first.</summary>
    Task<IReadOnlyList<NotificationDto>> ListAsync(string userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default);

    Task<int> UnreadCountAsync(string userId, CancellationToken ct = default);

    /// <summary>Marks one of the user's notifications as read. 404 for anyone else's.</summary>
    Task MarkReadAsync(string userId, int notificationId, CancellationToken ct = default);

    /// <summary>Marks all of the user's notifications as read and returns how many changed.</summary>
    Task<int> MarkAllReadAsync(string userId, CancellationToken ct = default);
}

/// <inheritdoc />
public class NotificationService(
    IUnitOfWork uow,
    INotificationDispatcher dispatcher,
    TimeProvider time,
    ILogger<NotificationService> logger) : INotificationService
{
    private const int MaxPageSize = 100;

    /// <inheritdoc />
    public async Task<NotificationDto> NotifyAsync(NotificationMessage message, CancellationToken ct = default)
    {
        var saved = await SaveAsync([message], ct);
        await DeliverAsync(saved, ct);
        return ToDto(saved[0].Entity);
    }

    /// <inheritdoc />
    public async Task NotifyManyAsync(IReadOnlyCollection<NotificationMessage> messages, CancellationToken ct = default)
    {
        if (messages.Count == 0)
        {
            return;
        }

        var saved = await SaveAsync(messages, ct);
        await DeliverAsync(saved, ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NotificationDto>> ListAsync(string userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default)
    {
        var query = uow.Repository<Notification>().Query().Where(n => n.UserId == userId);
        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var rows = await query
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((Math.Max(page, 1) - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        return rows.Select(ToDto).ToList();
    }

    /// <inheritdoc />
    public Task<int> UnreadCountAsync(string userId, CancellationToken ct = default)
        => uow.Repository<Notification>().Query().CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    /// <inheritdoc />
    public async Task MarkReadAsync(string userId, int notificationId, CancellationToken ct = default)
    {
        var notification = await uow.Repository<Notification>().Query()
                               .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct)
                           ?? throw new NotFoundException("Notification not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = time.GetUtcNow().UtcDateTime;
            await uow.SaveChangesAsync(ct);
        }
    }

    /// <inheritdoc />
    public async Task<int> MarkAllReadAsync(string userId, CancellationToken ct = default)
    {
        var unread = await uow.Repository<Notification>().Query()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(ct);

        var now = time.GetUtcNow().UtcDateTime;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
        }

        await uow.SaveChangesAsync(ct);
        return unread.Count;
    }

    private async Task<List<(Notification Entity, NotificationMessage Message)>> SaveAsync(
        IReadOnlyCollection<NotificationMessage> messages, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var saved = new List<(Notification, NotificationMessage)>(messages.Count);

        foreach (var m in messages)
        {
            var entity = new Notification
            {
                UserId = m.UserId,
                Type = m.Type,
                Title = Truncate(InputSanitizer.Clean(m.Title) ?? string.Empty, 200),
                Body = Truncate(InputSanitizer.Clean(m.Body) ?? string.Empty, 1000),
                Link = m.Link is null ? null : Truncate(m.Link, 300),
                IsRead = false,
                CreatedAt = now,
            };
            await uow.Repository<Notification>().AddAsync(entity, ct);
            saved.Add((entity, m));
        }

        await uow.SaveChangesAsync(ct);
        return saved;
    }

    private async Task DeliverAsync(List<(Notification Entity, NotificationMessage Message)> saved, CancellationToken ct)
    {
        foreach (var (entity, message) in saved)
        {
            try
            {
                await dispatcher.DispatchAsync(message, ToDto(entity), ct);
            }
            catch (Exception ex)
            {
                // The notification is saved, so the user still sees it in the list. Delivery must never break the action that caused it.
                logger.LogWarning(ex, "Notification {Id} for {UserId} could not be delivered.", entity.Id, entity.UserId);
            }
        }
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    internal static NotificationDto ToDto(Notification n)
        => new(n.Id, n.Type, n.Title, n.Body, n.Link, n.IsRead, n.CreatedAt);
}
