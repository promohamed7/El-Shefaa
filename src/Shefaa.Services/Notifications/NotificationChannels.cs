using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Notifications;

/// <summary>Settings for notification channels.</summary>
public class NotificationOptions
{
    /// <summary>Frontend address, used to turn a notification link into a full URL in emails (App:BaseUrl).</summary>
    public string AppBaseUrl { get; set; } = string.Empty;
}

/// <summary>
/// One way of delivering a saved notification (Strategy pattern, BE3-07). The dispatcher asks every channel whether
/// the message is for it and sends through the ones that agree. A new channel (for example web push) is one new class.
/// </summary>
public interface INotificationChannel
{
    /// <summary>Short name for logs.</summary>
    string Name { get; }

    /// <summary>True when this channel should deliver the message.</summary>
    bool AppliesTo(NotificationMessage message);

    Task SendAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default);
}

/// <summary>Delivers a saved notification to the user (BE3-02): through every channel that applies (BE3-07).</summary>
public interface INotificationDispatcher
{
    Task DispatchAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default);
}

/// <summary>Runs every channel that applies. One failing channel does not stop the others.</summary>
public class NotificationDispatcher(IEnumerable<INotificationChannel> channels, ILogger<NotificationDispatcher> logger)
    : INotificationDispatcher
{
    /// <inheritdoc />
    public async Task DispatchAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default)
    {
        foreach (var channel in channels.Where(c => c.AppliesTo(message)))
        {
            try
            {
                await channel.SendAsync(message, saved, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Channel {Channel} failed for notification {Id}.", channel.Name, saved.Id);
            }
        }
    }
}

/// <summary>Real-time in-app delivery through SignalR. Applies to every notification.</summary>
public class InAppChannel(INotificationPusher pusher) : INotificationChannel
{
    public string Name => "in-app";

    public bool AppliesTo(NotificationMessage message) => true;

    public Task SendAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default)
        => pusher.PushAsync(message.UserId, saved, ct);
}

/// <summary>
/// Email for events the user should not miss even when the app is closed, and for every urgent message.
/// Sent only to a confirmed email address.
/// </summary>
public class EmailChannel(UserManager<ApplicationUser> users, IEmailSender email, NotificationOptions options) : INotificationChannel
{
    private static readonly HashSet<NotificationType> EmailTypes =
    [
        NotificationType.RequestAccepted,
        NotificationType.ConsultationAnswered,
        NotificationType.SessionBooked,
        NotificationType.SessionCancelled,
        NotificationType.SessionCompleted,
        NotificationType.BloodResponseReceived,
        NotificationType.ListingExpiring,
        NotificationType.ReservationReleased,
    ];

    public string Name => "email";

    public bool AppliesTo(NotificationMessage message) => message.Urgent || EmailTypes.Contains(message.Type);

    public async Task SendAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(message.UserId);
        if (user?.Email is null || !user.EmailConfirmed)
        {
            return;
        }

        var body = message.Body;
        if (message.Link is not null && options.AppBaseUrl.Length > 0)
        {
            body += $"\n\n{options.AppBaseUrl.TrimEnd('/')}{message.Link}";
        }

        await email.SendAsync(user.Email, $"Shefaa: {message.Title}", body, ct);
    }
}

/// <summary>SMS for urgent messages only (critical blood requests), to a confirmed phone number (BE1-14).</summary>
public class SmsChannel(UserManager<ApplicationUser> users, ISmsSender sms) : INotificationChannel
{
    /// <summary>Keeps an SMS to one or two segments.</summary>
    private const int MaxLength = 300;

    public string Name => "sms";

    public bool AppliesTo(NotificationMessage message) => message.Urgent;

    public async Task SendAsync(NotificationMessage message, NotificationDto saved, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(message.UserId);
        if (string.IsNullOrEmpty(user?.PhoneNumber) || !user.PhoneNumberConfirmed)
        {
            return;
        }

        var text = $"Shefaa: {message.Title}. {message.Body}";
        await sms.SendAsync(user.PhoneNumber, text.Length <= MaxLength ? text : text[..MaxLength], ct);
    }
}
