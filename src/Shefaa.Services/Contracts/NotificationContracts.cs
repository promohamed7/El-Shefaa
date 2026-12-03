using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Notifications (BE3-02) ----

/// <summary>What another module asks the notification service to send.</summary>
public record NotificationMessage(string UserId, NotificationType Type, string Title, string Body, string? Link = null);

/// <summary>A notification as the client receives it, over REST and over the hub ("ReceiveNotification").</summary>
public record NotificationDto(
    int Id,
    NotificationType Type,
    string Title,
    string Body,
    string? Link,
    bool IsRead,
    DateTime CreatedAt);

/// <summary>Number of unread notifications, for the bell badge.</summary>
public record UnreadCountDto(int Count);
