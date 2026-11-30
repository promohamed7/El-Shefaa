namespace Shefaa.Core.Entities;

/// <summary>ENT-017 ChatMessage: one message in a chat thread (FR-026).</summary>
public class ChatMessage : IEntity
{
    public int Id { get; set; }

    public int ThreadId { get; set; }

    public ChatThread? Thread { get; set; }

    /// <summary>Sender (ApplicationUser.Id).</summary>
    public string SenderId { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }
}
