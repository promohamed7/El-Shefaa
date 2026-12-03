using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Chat;

/// <summary>Chat for accepted donation requests (BE2-10) and booked consultation sessions (BE3-05): who may enter, history and sending.</summary>
public interface IChatService
{
    /// <summary>
    /// True when the user is the seeker or the donor of the accepted request behind the thread, or the patient or the
    /// doctor of the booked or completed session behind it.
    /// </summary>
    Task<bool> CanAccessAsync(string userId, int threadId, CancellationToken ct = default);

    Task<IReadOnlyList<ChatThreadDto>> ListMyThreadsAsync(string userId, CancellationToken ct = default);

    /// <summary>Messages of a thread, oldest first. Use <paramref name="beforeId"/> to page back.</summary>
    Task<IReadOnlyList<ChatMessageDto>> GetMessagesAsync(string userId, int threadId, int? beforeId, int take, CancellationToken ct = default);

    /// <summary>Saves a message. Throws 404 for a thread the user cannot enter and 400 for empty or too long text.</summary>
    Task<ChatMessageDto> SendAsync(string userId, int threadId, string content, CancellationToken ct = default);
}

/// <inheritdoc />
public class ChatService(IUnitOfWork uow, UserManager<ApplicationUser> users, TimeProvider time) : IChatService
{
    private const int MaxLength = 2000;
    private const int MaxPage = 100;

    // Only accepted requests have a usable donation chat.
    private IQueryable<ChatThread> AccessibleThreads(string userId) =>
        uow.Repository<ChatThread>().Query().Where(t =>
            t.DonationRequest != null
            && t.DonationRequest.Status == RequestStatus.Accepted
            && (t.DonationRequest.SeekerId == userId || t.DonationRequest.Listing!.DonorId == userId));

    // BE3-05: a session chat is open to its patient and doctor while the session is booked, and readable after it is completed.
    private IQueryable<ChatThread> SessionThreads(string userId) =>
        uow.Repository<ChatThread>().Query().Where(t =>
            t.Consultation != null
            && (t.Consultation.Status == ConsultationStatus.Booked || t.Consultation.Status == ConsultationStatus.Completed)
            && (t.Consultation.PatientId == userId || t.Consultation.DoctorId == userId));

    /// <inheritdoc />
    public async Task<bool> CanAccessAsync(string userId, int threadId, CancellationToken ct = default)
        => await AccessibleThreads(userId).AnyAsync(t => t.Id == threadId, ct)
           || await SessionThreads(userId).AnyAsync(t => t.Id == threadId, ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ChatThreadDto>> ListMyThreadsAsync(string userId, CancellationToken ct = default)
    {
        var rows = await AccessibleThreads(userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new
            {
                ThreadId = t.Id,
                RequestId = t.DonationRequest!.Id,
                ListingId = t.DonationRequest.ListingId,
                Item = t.DonationRequest.Listing!.Medicine != null
                    ? t.DonationRequest.Listing.Medicine.BrandName
                    : t.DonationRequest.Listing.EquipmentType!.Name,
                SeekerId = t.DonationRequest.SeekerId,
                DonorId = t.DonationRequest.Listing.DonorId,
                t.CreatedAt,
            })
            .ToListAsync(ct);

        var otherIds = rows.Select(r => r.SeekerId == userId ? r.DonorId : r.SeekerId).Distinct().ToList();
        var names = await NamesAsync(otherIds, ct);

        return rows.Select(r => new ChatThreadDto(
            r.ThreadId,
            r.RequestId,
            r.ListingId,
            r.Item,
            names.GetValueOrDefault(r.SeekerId == userId ? r.DonorId : r.SeekerId, string.Empty),
            r.CreatedAt)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ChatMessageDto>> GetMessagesAsync(string userId, int threadId, int? beforeId, int take, CancellationToken ct = default)
    {
        await EnsureAccessAsync(userId, threadId, ct);

        var messages = uow.Repository<ChatMessage>().Query().Where(m => m.ThreadId == threadId);
        if (beforeId is not null)
        {
            messages = messages.Where(m => m.Id < beforeId);
        }

        var rows = await messages.OrderByDescending(m => m.Id).Take(Math.Clamp(take, 1, MaxPage)).ToListAsync(ct);
        rows.Reverse();

        var names = await NamesAsync(rows.Select(m => m.SenderId).Distinct().ToList(), ct);
        return rows.Select(m => ToDto(m, names)).ToList();
    }

    /// <inheritdoc />
    public async Task<ChatMessageDto> SendAsync(string userId, int threadId, string content, CancellationToken ct = default)
    {
        await EnsureAccessAsync(userId, threadId, ct);

        // BE3-05: a completed session keeps its history but takes no new messages.
        var sessionEnded = await uow.Repository<ChatThread>().Query()
            .AnyAsync(t => t.Id == threadId && t.Consultation != null && t.Consultation.Status != ConsultationStatus.Booked, ct);
        if (sessionEnded)
        {
            throw new BusinessRuleException("This session has ended. The chat is read-only.");
        }

        var text = InputSanitizer.Clean(content)?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            throw new BusinessRuleException("A message cannot be empty.");
        }

        if (text.Length > MaxLength)
        {
            throw new BusinessRuleException($"A message can be at most {MaxLength} characters.");
        }

        var message = new ChatMessage
        {
            ThreadId = threadId,
            SenderId = userId,
            Content = text,
            SentAt = time.GetUtcNow().UtcDateTime,
        };
        await uow.Repository<ChatMessage>().AddAsync(message, ct);
        await uow.SaveChangesAsync(ct);

        var names = await NamesAsync([userId], ct);
        return ToDto(message, names);
    }

    private async Task EnsureAccessAsync(string userId, int threadId, CancellationToken ct)
    {
        if (!await CanAccessAsync(userId, threadId, ct))
        {
            throw new NotFoundException("Chat not found.");
        }
    }

    private async Task<Dictionary<string, string>> NamesAsync(List<string> ids, CancellationToken ct)
        => await users.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName ?? string.Empty, ct);

    private static ChatMessageDto ToDto(ChatMessage m, Dictionary<string, string> names)
        => new(m.Id, m.ThreadId, m.SenderId, names.GetValueOrDefault(m.SenderId, string.Empty), m.Content, m.SentAt);
}