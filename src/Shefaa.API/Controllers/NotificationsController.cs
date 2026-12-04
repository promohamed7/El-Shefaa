using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Contracts;
using Shefaa.Services.Notifications;

namespace Shefaa.API.Controllers;

/// <summary>The notifications center: list, unread badge and marking as read (BE3-02). New ones also arrive on /hubs/notifications.</summary>
[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController(INotificationService notifications) : ApiControllerBase
{
    /// <summary>The caller's notifications, newest first.</summary>
    /// <param name="unreadOnly">Only unread ones.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Items per page (1 to 100).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> List(
        [FromQuery] bool unreadOnly, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await notifications.ListAsync(CurrentUserId, unreadOnly, page, pageSize, ct));

    /// <summary>How many notifications the caller has not read, for the bell badge.</summary>
    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountDto>> UnreadCount(CancellationToken ct) =>
        Ok(new UnreadCountDto(await notifications.UnreadCountAsync(CurrentUserId, ct)));

    /// <summary>Marks one notification as read. Returns 404 for anyone else's.</summary>
    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
    {
        await notifications.MarkReadAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    /// <summary>Marks all of the caller's notifications as read.</summary>
    [HttpPut("read-all")]
    public async Task<ActionResult<UnreadCountDto>> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(CurrentUserId, ct);
        return Ok(new UnreadCountDto(0));
    }
}
