using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Shefaa.Services.Chat;
using Shefaa.Services.Common;

namespace Shefaa.API.Hubs;

/// <summary>
/// Real-time chat for accepted donation requests (BE2-10, FR-026) and booked consultation sessions (BE3-05). Clients connect to /hubs/chat with the access token,
/// call JoinThread, then SendMessage; everyone in the thread receives "ReceiveMessage".
/// </summary>
[Authorize]
public class ChatHub(IChatService chat) : Hub
{
    public static string GroupName(int threadId) => $"thread-{threadId}";

    private string UserId => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new HubException("Unauthorized.");

    /// <summary>Starts receiving the messages of a thread. Only its seeker and donor may join.</summary>
    public async Task JoinThread(int threadId)
    {
        if (!await chat.CanAccessAsync(UserId, threadId, Context.ConnectionAborted))
        {
            throw new HubException("Chat not found.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(threadId));
    }

    /// <summary>Stops receiving the messages of a thread.</summary>
    public Task LeaveThread(int threadId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(threadId));

    /// <summary>Saves a message and pushes it to everyone who joined the thread.</summary>
    public async Task SendMessage(int threadId, string content)
    {
        try
        {
            var message = await chat.SendAsync(UserId, threadId, content, Context.ConnectionAborted);
            await Clients.Group(GroupName(threadId)).SendAsync("ReceiveMessage", message);
        }
        catch (NotFoundException)
        {
            throw new HubException("Chat not found.");
        }
        catch (BusinessRuleException ex)
        {
            throw new HubException(ex.Message);
        }
    }
}