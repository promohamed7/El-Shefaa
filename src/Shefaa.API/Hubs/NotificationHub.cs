using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Shefaa.Services.Contracts;
using Shefaa.Services.Notifications;

namespace Shefaa.API.Hubs;

/// <summary>
/// Real-time notifications (BE3-02). Clients connect to /hubs/notifications with <c>?access_token=</c> and listen for
/// "ReceiveNotification". SignalR maps each connection to its user from the token's NameIdentifier claim, so the
/// server sends to <c>Clients.User(userId)</c> and every open tab of that user receives it. Clients send nothing.
/// </summary>
[Authorize]
public class NotificationHub : Hub
{
    /// <summary>Name of the client method that receives a <see cref="NotificationDto"/>.</summary>
    public const string ReceiveMethod = "ReceiveNotification";
}

/// <summary>Sends saved notifications through <see cref="NotificationHub"/>.</summary>
public class SignalRNotificationPusher(IHubContext<NotificationHub> hub) : INotificationPusher
{
    /// <inheritdoc />
    public Task PushAsync(string userId, NotificationDto notification, CancellationToken ct = default)
        => hub.Clients.User(userId).SendAsync(NotificationHub.ReceiveMethod, notification, ct);
}
