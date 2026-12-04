namespace Shefaa.Services.Contracts;

// ---- Chat (BE2-10) ----

/// <summary>A chat message as sent to clients.</summary>
public record ChatMessageDto(int Id, int ThreadId, string SenderId, string SenderName, string Content, DateTime SentAt);

/// <summary>One of the caller's chats, with the person on the other side.</summary>
public record ChatThreadDto(int ThreadId, int RequestId, int ListingId, string ItemName, string OtherPartyName, DateTime CreatedAt);

/// <summary>Body for sending a message over REST.</summary>
public record SendMessageInput(string Content);