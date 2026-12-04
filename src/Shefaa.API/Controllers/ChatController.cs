using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Shefaa.API.Hubs;
using Shefaa.Services.Chat;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Chat of accepted donation requests over REST: the caller's chats, history and sending (BE2-10).</summary>
[ApiController]
[Authorize]
[Route("api/chat")]
public class ChatController(IChatService chat, IHubContext<ChatHub> hub) : ApiControllerBase
{
    /// <summary>The caller's chats (one per accepted request), newest first.</summary>
    [HttpGet("threads")]
    public async Task<ActionResult<IReadOnlyList<ChatThreadDto>>> Threads(CancellationToken ct) =>
        Ok(await chat.ListMyThreadsAsync(CurrentUserId, ct));

    /// <summary>Messages of a chat, oldest first. Returns 404 when the caller is not part of it.</summary>
    /// <param name="threadId">Chat id.</param>
    /// <param name="beforeId">Only messages older than this id, to load earlier history.</param>
    /// <param name="take">How many messages (1 to 100).</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("threads/{threadId:int}/messages")]
    public async Task<ActionResult<IReadOnlyList<ChatMessageDto>>> Messages(
        int threadId, [FromQuery] int? beforeId, CancellationToken ct, [FromQuery] int take = 50) =>
        Ok(await chat.GetMessagesAsync(CurrentUserId, threadId, beforeId, take, ct));

    /// <summary>
    /// Sends a message (up to 2000 characters). It is also pushed to everyone connected to the chat through the hub.
    /// Returns 404 when the caller is not part of the chat.
    /// </summary>
    [HttpPost("threads/{threadId:int}/messages")]
    public async Task<ActionResult<ChatMessageDto>> Send(int threadId, [FromBody] SendMessageInput input, CancellationToken ct)
    {
        var message = await chat.SendAsync(CurrentUserId, threadId, input.Content, ct);
        await hub.Clients.Group(ChatHub.GroupName(threadId)).SendAsync("ReceiveMessage", message, ct);
        return Created($"api/chat/threads/{threadId}/messages", message);
    }
}