using Shefaa.Services.Contracts;

namespace Shefaa.Services.Notifications;

/// <summary>Delivers a saved notification to the user (BE3-02). BE3-07 adds email and SMS channels behind it.</summary>
public interface INotificationDispatcher
{
    Task DispatchAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default);
}

/// <summary>Real-time in-app delivery only.</summary>
public class InAppNotificationDispatcher(INotificationPusher pusher) : INotificationDispatcher
{
    /// <inheritdoc />
    public Task DispatchAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default)
        => pusher.PushAsync(message.UserId, saved, ct);
}
