using Shefaa.Core.Enums;

namespace Shefaa.Core.Entities;

/// <summary>Notification: one in-app message to one user, kept so it can be read later (BE3-02).</summary>
public class Notification : IEntity
{
    public int Id { get; set; }

    /// <summary>Recipient (ApplicationUser.Id).</summary>
    public string UserId { get; set; } = string.Empty;

    public NotificationType Type { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    /// <summary>Client route to open, for example <c>/requests/12</c>. Optional.</summary>
    public string? Link { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ReadAt { get; set; }
}
