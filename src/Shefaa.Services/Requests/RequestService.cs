using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings.State;
using Shefaa.Services.Listings;
using Shefaa.Services.Listings.Handover;
using System.Security.Cryptography;

namespace Shefaa.Services.Requests;

/// <summary>Limits on how many requests a seeker may send (FR-023). Defaults are our assumption; confirm with the team.</summary>
public class RequestOptions
{
    /// <summary>Most pending requests one seeker may have at the same time.</summary>
    public int MaxPendingRequests { get; set; } = 3;

    /// <summary>Minutes a seeker must wait after one request before sending another.</summary>
    public int CooldownMinutes { get; set; } = 5;
}

/// <summary>Seekers request listings and donors see the requests on theirs (BE2-08). Accepting and declining is BE2-09.</summary>
public interface IRequestService
{
    Task<RequestDto> CreateAsync(string seekerId, int listingId, CreateRequestInput input, ImageUpload? prescription = null, CancellationToken ct = default);

    /// <summary>The prescription photo of a request. Only its seeker and the listing's donor may open it; anyone else gets 404.</summary>
    Task<PrescriptionFile> GetPrescriptionAsync(string userId, int requestId, CancellationToken ct = default);

    Task<IReadOnlyList<RequestDto>> ListMineAsync(string seekerId, RequestStatus? status, CancellationToken ct = default);

    /// <summary>The seeker takes a pending request back. If no pending request is left, the listing becomes Available again.</summary>
    Task WithdrawAsync(string seekerId, int requestId, CancellationToken ct = default);

    /// <summary>The requests on one of the donor's own listings.</summary>
    Task<IReadOnlyList<IncomingRequestDto>> ListForListingAsync(string donorId, int listingId, CancellationToken ct = default);

    /// <summary>
    /// The donor accepts a pending request. In one transaction: the listing is reserved, the other pending
    /// requests are declined and a chat thread opens (FR-025).
    /// </summary>
    Task<AcceptedRequestDto> AcceptAsync(string donorId, int requestId, CancellationToken ct = default);

    /// <summary>The donor declines a pending request. If none is left pending, the listing becomes Available again.</summary>
    Task DeclineAsync(string donorId, int requestId, CancellationToken ct = default);

    /// <summary>Chat thread and the location revealed by the handover method. Only for an accepted request, and only its seeker or donor.</summary>
    Task<HandoverInfoDto> GetHandoverAsync(string userId, int requestId, CancellationToken ct = default);
}

/// <inheritdoc />
public class RequestService(
    IUnitOfWork uow,
    UserManager<ApplicationUser> users,
    IFileStorage storage,
    HandoverStrategyFactory handover,
    RequestOptions options,
    TimeProvider time) : IRequestService
{
    /// <inheritdoc />
    /// <inheritdoc />
    public async Task<RequestDto> CreateAsync(string seekerId, int listingId, CreateRequestInput input, ImageUpload? prescription = null, CancellationToken ct = default)
    {
        var listing = await uow.Repository<DonationListing>().Query()
                          .Include(l => l.Medicine).ThenInclude(m => m!.Category)
                          .Include(l => l.EquipmentType)
                          .FirstOrDefaultAsync(l => l.Id == listingId, ct);

        // Only listings that still take requests; anything else looks missing.
        if (listing is null || listing.Status is not (ListingStatus.Available or ListingStatus.Requested))
        {
            throw new NotFoundException("Listing not found.");
        }

        if (listing.DonorId == seekerId)
        {
            throw new ForbiddenException("You cannot request your own listing.");
        }

        if (input.Quantity > listing.Quantity)
        {
            throw new BusinessRuleException($"Only {listing.Quantity} available.");
        }

        if (input.DependentId is not null)
        {
            var ownsDependent = await uow.Repository<Dependent>().Query()
                .AnyAsync(d => d.Id == input.DependentId && d.UserId == seekerId, ct);
            if (!ownsDependent) throw new NotFoundException("Dependent not found.");
        }

        if (listing.Medicine?.Category?.RequiresPrescription == true && prescription is null)
        {
            throw new BusinessRuleException("This medicine needs a prescription photo (FR-020).");
        }

        var requests = uow.Repository<DonationRequest>().Query();

        if (await requests.AnyAsync(r => r.ListingId == listingId && r.SeekerId == seekerId && r.Status == RequestStatus.Pending, ct))
        {
            throw new ConflictException("You already have a pending request for this listing.");
        }

        var pending = await requests.CountAsync(r => r.SeekerId == seekerId && r.Status == RequestStatus.Pending, ct);
        if (pending >= options.MaxPendingRequests)
        {
            throw new BusinessRuleException($"You can have at most {options.MaxPendingRequests} pending requests. Withdraw one first.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        var last = await requests.Where(r => r.SeekerId == seekerId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => (DateTime?)r.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (last is not null && now < last.Value.AddMinutes(options.CooldownMinutes))
        {
            var wait = (int)Math.Ceiling((last.Value.AddMinutes(options.CooldownMinutes) - now).TotalMinutes);
            throw new BusinessRuleException($"Please wait {wait} minute(s) before sending another request.");
        }

        // The prescription is saved only after every check passed, in private storage.
        string? prescriptionKey = null;
        if (prescription is not null)
        {
            prescriptionKey = await storage.SavePrivateAsync(prescription.Content, ImageRules.ExtensionFor(prescription.ContentType), ct);
        }

        var request = new DonationRequest
        {
            ListingId = listingId,
            SeekerId = seekerId,
            DependentId = input.DependentId,
            Quantity = input.Quantity,
            Message = InputSanitizer.Clean(input.Message),
            PrescriptionUrl = prescriptionKey,
            Status = RequestStatus.Pending,
            CreatedAt = now,
        };
        await uow.Repository<DonationRequest>().AddAsync(request, ct);

        // The first request moves the listing to Requested. The request and the state change save together.
        if (listing.Status == ListingStatus.Available)
        {
            ListingStateMachine.Transition(listing, ListingStatus.Requested);
        }

        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch
        {
            if (prescriptionKey is not null) await storage.DeletePrivateAsync(prescriptionKey, ct);
            throw;
        }

        return new RequestDto(
            request.Id,
            listingId,
            listing.Medicine?.BrandName ?? listing.EquipmentType!.Name,
            request.Quantity,
            request.Message,
            request.DependentId,
            request.PrescriptionUrl is not null,
            request.Status,
            request.CreatedAt);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RequestDto>> ListMineAsync(string seekerId, RequestStatus? status, CancellationToken ct = default)
    {
        var requests = uow.Repository<DonationRequest>().Query().Where(r => r.SeekerId == seekerId);

        if (status is not null)
        {
            requests = requests.Where(r => r.Status == status);
        }

        return await requests
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new RequestDto(
                r.Id,
                r.ListingId,
                r.Listing!.Medicine != null ? r.Listing.Medicine.BrandName : r.Listing.EquipmentType!.Name,
                r.Quantity,
                r.Message,
                r.DependentId,
                r.PrescriptionUrl != null,
                r.Status,
                r.CreatedAt))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task WithdrawAsync(string seekerId, int requestId, CancellationToken ct = default)
    {
        var request = await uow.Repository<DonationRequest>().Query()
                          .FirstOrDefaultAsync(r => r.Id == requestId && r.SeekerId == seekerId, ct)
                      ?? throw new NotFoundException("Request not found.");

        if (request.Status != RequestStatus.Pending)
        {
            throw new ConflictException("Only a pending request can be withdrawn.");
        }

        request.Status = RequestStatus.Withdrawn;

        var listing = await uow.Repository<DonationListing>().GetByIdAsync(request.ListingId, ct);
        var otherPending = await uow.Repository<DonationRequest>().Query()
            .AnyAsync(r => r.ListingId == request.ListingId && r.Id != request.Id && r.Status == RequestStatus.Pending, ct);

        if (listing is { Status: ListingStatus.Requested } && !otherPending)
        {
            ListingStateMachine.Transition(listing, ListingStatus.Available);
        }

        await uow.SaveChangesAsync(ct);
    }
    /// <inheritdoc />
    public async Task<PrescriptionFile> GetPrescriptionAsync(string userId, int requestId, CancellationToken ct = default)
    {
        var request = await uow.Repository<DonationRequest>().Query()
                          .Where(r => r.Id == requestId && r.PrescriptionUrl != null
                                      && (r.SeekerId == userId || r.Listing!.DonorId == userId))
                          .FirstOrDefaultAsync(ct)
                      ?? throw new NotFoundException("Prescription not found.");

        var stream = await storage.OpenPrivateReadAsync(request.PrescriptionUrl!, ct)
                     ?? throw new NotFoundException("Prescription not found.");

        var type = Path.GetExtension(request.PrescriptionUrl!).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg",
        };
        return new PrescriptionFile(stream, type);
    }
    /// <inheritdoc />
    public async Task<AcceptedRequestDto> AcceptAsync(string donorId, int requestId, CancellationToken ct = default)
    {
        var request = await uow.Repository<DonationRequest>().Query()
                          .Include(r => r.Listing)
                          .FirstOrDefaultAsync(r => r.Id == requestId && r.Listing!.DonorId == donorId, ct)
                      ?? throw new NotFoundException("Request not found.");

        if (request.Status != RequestStatus.Pending)
        {
            throw new ConflictException("Only a pending request can be accepted.");
        }

        var listing = request.Listing!;

        // Throws 409 when the listing is not in a state that can be reserved.
        ListingStateMachine.Transition(listing, ListingStatus.Reserved);
        listing.HandoverCode = RandomNumberGenerator.GetInt32(0, 10000).ToString("D4");
        listing.HandoverFailedAttempts = 0;
        request.Status = RequestStatus.Accepted;

        var others = await uow.Repository<DonationRequest>().Query()
            .Where(r => r.ListingId == listing.Id && r.Id != request.Id && r.Status == RequestStatus.Pending)
            .ToListAsync(ct);
        foreach (var other in others)
        {
            other.Status = RequestStatus.Declined;
        }

        var thread = new ChatThread { DonationRequestId = request.Id, CreatedAt = time.GetUtcNow().UtcDateTime };
        await uow.Repository<ChatThread>().AddAsync(thread, ct);

        // One save: reserve, accept, decline the others and open the chat all commit together or not at all.
        await uow.SaveChangesAsync(ct);

        return new AcceptedRequestDto(request.Id, listing.Id, thread.Id, others.Count);
    }

    /// <inheritdoc />
    public async Task DeclineAsync(string donorId, int requestId, CancellationToken ct = default)
    {
        var request = await uow.Repository<DonationRequest>().Query()
                          .Include(r => r.Listing)
                          .FirstOrDefaultAsync(r => r.Id == requestId && r.Listing!.DonorId == donorId, ct)
                      ?? throw new NotFoundException("Request not found.");

        if (request.Status != RequestStatus.Pending)
        {
            throw new ConflictException("Only a pending request can be declined.");
        }

        request.Status = RequestStatus.Declined;

        var listing = request.Listing!;
        var otherPending = await uow.Repository<DonationRequest>().Query()
            .AnyAsync(r => r.ListingId == listing.Id && r.Id != request.Id && r.Status == RequestStatus.Pending, ct);

        if (listing.Status == ListingStatus.Requested && !otherPending)
        {
            ListingStateMachine.Transition(listing, ListingStatus.Available);
        }

        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<HandoverInfoDto> GetHandoverAsync(string userId, int requestId, CancellationToken ct = default)
    {
        var request = await uow.Repository<DonationRequest>().Query()
                          .Include(r => r.Listing)
                          .FirstOrDefaultAsync(r => r.Id == requestId && (r.SeekerId == userId || r.Listing!.DonorId == userId), ct)
                      ?? throw new NotFoundException("Request not found.");

        if (request.Status != RequestStatus.Accepted)
        {
            throw new ConflictException("The request has not been accepted.");
        }

        var listing = request.Listing!;
        var thread = await uow.Repository<ChatThread>().Query()
                         .FirstOrDefaultAsync(t => t.DonationRequestId == requestId, ct)
                     ?? throw new NotFoundException("Chat not found.");

        PartnerProfile? partner = null;
        if (listing.PartnerId is not null)
        {
            partner = await uow.Repository<PartnerProfile>().GetByIdAsync(listing.PartnerId.Value, ct);
        }

        var revealed = handover.For(listing.HandoverMethod).LocationForSeeker(listing, partner);

        return new HandoverInfoDto(
             requestId,
             listing.Id,
             thread.Id,
             listing.HandoverMethod,
             revealed is null ? null : new RevealedLocationDto(revealed.Description, revealed.Lat, revealed.Lng),
             request.SeekerId == userId ? listing.HandoverCode : null);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IncomingRequestDto>> ListForListingAsync(string donorId, int listingId, CancellationToken ct = default)
    {
        var owns = await uow.Repository<DonationListing>().Query()
            .AnyAsync(l => l.Id == listingId && l.DonorId == donorId, ct);
        if (!owns) throw new NotFoundException("Listing not found.");

        var requests = await uow.Repository<DonationRequest>().Query()
            .Where(r => r.ListingId == listingId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var seekerIds = requests.Select(r => r.SeekerId).Distinct().ToList();
        var seekers = await users.Users
            .Where(u => seekerIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.TrustScore })
            .ToDictionaryAsync(u => u.Id, ct);

        var dependentIds = requests.Where(r => r.DependentId != null).Select(r => r.DependentId!.Value).Distinct().ToList();
        var dependents = await uow.Repository<Dependent>().Query()
            .Where(d => dependentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.Name, ct);

        return requests.Select(r => new IncomingRequestDto(
            r.Id,
            seekers.TryGetValue(r.SeekerId, out var s) ? s.FullName ?? string.Empty : string.Empty,
            seekers.TryGetValue(r.SeekerId, out var t) ? t.TrustScore : 0,
            r.Quantity,
            r.Message,
            r.DependentId is { } id && dependents.TryGetValue(id, out var name) ? name : null,
            r.PrescriptionUrl is not null,
            r.Status,
            r.CreatedAt)).ToList();
    }
}