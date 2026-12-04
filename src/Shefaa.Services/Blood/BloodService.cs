using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Listings.Geo;
using Shefaa.Services.Notifications;

namespace Shefaa.Services.Blood;

/// <summary>Blood donation rules. Defaults are our assumption; confirm with the team.</summary>
public class BloodOptions
{
    /// <summary>Days a donor waits after a whole-blood donation before being alerted again.</summary>
    public int DaysBetweenDonations { get; set; } = 90;

    public int DefaultRadiusKm { get; set; } = 25;

    /// <summary>Most open requests one user may have at the same time.</summary>
    public int MaxOpenRequestsPerUser { get; set; } = 3;
}

/// <summary>Blood donors, blood requests, compatibility and radius matching (BE3-06).</summary>
public interface IBloodService
{
    /// <summary>Registers the caller as a donor or updates the registration.</summary>
    Task<BloodDonorDto> RegisterDonorAsync(string userId, RegisterDonorRequest request, CancellationToken ct = default);

    /// <summary>The caller's donor registration. 404 when they are not registered.</summary>
    Task<BloodDonorDto> GetMyDonorAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Posts a blood request and alerts every available, eligible donor with a compatible type inside the radius.
    /// Critical requests also go out by SMS (BE3-07).
    /// </summary>
    Task<BloodRequestDto> CreateRequestAsync(string requesterId, CreateBloodRequest request, CancellationToken ct = default);

    /// <summary>The caller's blood requests, newest first.</summary>
    Task<IReadOnlyList<BloodRequestDto>> ListMyRequestsAsync(string requesterId, CancellationToken ct = default);

    /// <summary>Open requests the calling donor can answer (compatible type, inside the request's radius), most urgent first.</summary>
    Task<IReadOnlyList<NearbyBloodRequestDto>> ListNearbyAsync(string donorUserId, CancellationToken ct = default);

    /// <summary>A registered, compatible donor answers an open request. The requester is notified.</summary>
    Task RespondAsync(string donorUserId, int requestId, string? message, CancellationToken ct = default);

    /// <summary>The donors who answered one of the caller's requests, nearest first, with their phone numbers.</summary>
    Task<IReadOnlyList<BloodResponderDto>> ListRespondersAsync(string requesterId, int requestId, CancellationToken ct = default);

    /// <summary>The requester closes an open request as fulfilled or cancelled.</summary>
    Task CloseRequestAsync(string requesterId, int requestId, bool fulfilled, CancellationToken ct = default);
}

/// <inheritdoc />
public class BloodService(
    IUnitOfWork uow,
    UserManager<ApplicationUser> users,
    INotificationService notifications,
    BloodOptions options,
    TimeProvider time) : IBloodService
{
    /// <inheritdoc />
    public async Task<BloodDonorDto> RegisterDonorAsync(string userId, RegisterDonorRequest request, CancellationToken ct = default)
    {
        RequireBloodType(request.BloodType);

        if (request.LastDonationDate > Today())
        {
            throw new BusinessRuleException("The last donation date cannot be in the future.");
        }

        var donor = await uow.Repository<BloodDonor>().Query().FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (donor is null)
        {
            donor = new BloodDonor { UserId = userId, CreatedAt = time.GetUtcNow().UtcDateTime };
            await uow.Repository<BloodDonor>().AddAsync(donor, ct);
        }

        donor.BloodType = request.BloodType;
        donor.Governorate = InputSanitizer.Clean(request.Governorate) ?? string.Empty;
        donor.LocationLat = request.Lat;
        donor.LocationLng = request.Lng;
        donor.IsAvailable = request.IsAvailable;
        donor.LastDonationDate = request.LastDonationDate;
        await uow.SaveChangesAsync(ct);

        return ToDto(donor);
    }

    /// <inheritdoc />
    public async Task<BloodDonorDto> GetMyDonorAsync(string userId, CancellationToken ct = default)
    {
        var donor = await uow.Repository<BloodDonor>().Query().FirstOrDefaultAsync(d => d.UserId == userId, ct)
                    ?? throw new NotFoundException("You are not registered as a blood donor.");
        return ToDto(donor);
    }

    /// <inheritdoc />
    public async Task<BloodRequestDto> CreateRequestAsync(string requesterId, CreateBloodRequest request, CancellationToken ct = default)
    {
        RequireBloodType(request.BloodType);

        var open = await uow.Repository<BloodRequest>().Query()
            .CountAsync(r => r.RequesterId == requesterId && r.Status == BloodRequestStatus.Open, ct);
        if (open >= options.MaxOpenRequestsPerUser)
        {
            throw new BusinessRuleException($"You can have at most {options.MaxOpenRequestsPerUser} open blood requests. Close one first.");
        }

        var bloodRequest = new BloodRequest
        {
            RequesterId = requesterId,
            BloodType = request.BloodType,
            Units = request.Units,
            HospitalName = InputSanitizer.Clean(request.HospitalName) ?? string.Empty,
            Governorate = InputSanitizer.Clean(request.Governorate) ?? string.Empty,
            LocationLat = request.Lat,
            LocationLng = request.Lng,
            RadiusKm = request.RadiusKm ?? options.DefaultRadiusKm,
            Urgency = request.Urgency,
            Note = InputSanitizer.Clean(request.Note),
            Status = BloodRequestStatus.Open,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };

        var donors = await FindMatchingDonorsAsync(bloodRequest, ct);
        bloodRequest.AlertedDonors = donors.Count;

        await uow.Repository<BloodRequest>().AddAsync(bloodRequest, ct);
        await uow.SaveChangesAsync(ct);

        var urgent = bloodRequest.Urgency == NeedUrgency.Critical;
        await notifications.NotifyManyAsync(donors.Select(d => new NotificationMessage(
            d.Donor.UserId,
            NotificationType.BloodRequestNearby,
            urgent ? $"URGENT: {bloodRequest.BloodType} blood needed nearby" : $"{bloodRequest.BloodType} blood needed nearby",
            $"{bloodRequest.Units} unit(s) needed at {bloodRequest.HospitalName}, {d.DistanceKm:0.#} km from you. Your type ({d.Donor.BloodType}) is compatible.",
            $"/blood/requests/{bloodRequest.Id}",
            urgent)).ToList(), ct);

        return ToDto(bloodRequest, 0);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BloodRequestDto>> ListMyRequestsAsync(string requesterId, CancellationToken ct = default)
    {
        var rows = await uow.Repository<BloodRequest>().Query()
            .Where(r => r.RequesterId == requesterId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new { Request = r, Responses = r.Responses.Count })
            .ToListAsync(ct);

        return rows.Select(r => ToDto(r.Request, r.Responses)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NearbyBloodRequestDto>> ListNearbyAsync(string donorUserId, CancellationToken ct = default)
    {
        var donor = await RequireDonorAsync(donorUserId, ct);
        var recipientTypes = BloodGroups.All.Where(t => BloodGroups.CanDonate(donor.BloodType, t)).ToList();

        var open = await uow.Repository<BloodRequest>().Query()
            .Where(r => r.Status == BloodRequestStatus.Open
                        && r.RequesterId != donorUserId
                        && recipientTypes.Contains(r.BloodType))
            .Select(r => new
            {
                Request = r,
                Responded = r.Responses.Any(x => x.DonorUserId == donorUserId),
            })
            .ToListAsync(ct);

        return open
            .Select(x => new
            {
                x.Request,
                x.Responded,
                Distance = GeoMath.DistanceKm(donor.LocationLat, donor.LocationLng, x.Request.LocationLat, x.Request.LocationLng),
            })
            .Where(x => x.Distance <= x.Request.RadiusKm)
            .OrderByDescending(x => x.Request.Urgency)
            .ThenBy(x => x.Distance)
            .Select(x => new NearbyBloodRequestDto(
                x.Request.Id,
                x.Request.BloodType,
                x.Request.Units,
                x.Request.HospitalName,
                x.Request.Governorate,
                x.Request.Urgency,
                x.Request.Note,
                Math.Round(x.Distance, 1),
                x.Responded,
                x.Request.CreatedAt))
            .ToList();
    }

    /// <inheritdoc />
    public async Task RespondAsync(string donorUserId, int requestId, string? message, CancellationToken ct = default)
    {
        var donor = await RequireDonorAsync(donorUserId, ct);

        var request = await uow.Repository<BloodRequest>().Query()
                          .FirstOrDefaultAsync(r => r.Id == requestId, ct)
                      ?? throw new NotFoundException("Blood request not found.");

        if (request.RequesterId == donorUserId)
        {
            throw new BusinessRuleException("You cannot respond to your own request.");
        }

        if (request.Status != BloodRequestStatus.Open)
        {
            throw new ConflictException("This request is closed.");
        }

        if (!BloodGroups.CanDonate(donor.BloodType, request.BloodType))
        {
            throw new BusinessRuleException($"Blood type {donor.BloodType} cannot be given to a {request.BloodType} patient.");
        }

        var responses = uow.Repository<BloodResponse>();
        if (await responses.Query().AnyAsync(r => r.BloodRequestId == requestId && r.DonorUserId == donorUserId, ct))
        {
            throw new ConflictException("You have already responded to this request.");
        }

        var text = InputSanitizer.Clean(message);
        if (text?.Length > 500)
        {
            throw new BusinessRuleException("The message can be at most 500 characters.");
        }

        await responses.AddAsync(new BloodResponse
        {
            BloodRequestId = requestId,
            DonorUserId = donorUserId,
            Message = string.IsNullOrEmpty(text) ? null : text,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        }, ct);
        await uow.SaveChangesAsync(ct);

        await notifications.NotifyAsync(new NotificationMessage(
            request.RequesterId,
            NotificationType.BloodResponseReceived,
            "A donor responded to your blood request",
            $"A {donor.BloodType} donor is ready to donate at {request.HospitalName}. Open the request to contact them.",
            $"/blood/requests/{request.Id}",
            request.Urgency == NeedUrgency.Critical), ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BloodResponderDto>> ListRespondersAsync(string requesterId, int requestId, CancellationToken ct = default)
    {
        var request = await uow.Repository<BloodRequest>().Query()
                          .Include(r => r.Responses)
                          .FirstOrDefaultAsync(r => r.Id == requestId && r.RequesterId == requesterId, ct)
                      ?? throw new NotFoundException("Blood request not found.");

        var donorIds = request.Responses.Select(r => r.DonorUserId).ToList();
        var donors = await uow.Repository<BloodDonor>().Query()
            .Where(d => donorIds.Contains(d.UserId))
            .ToDictionaryAsync(d => d.UserId, ct);
        var people = await users.Users
            .Where(u => donorIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.PhoneNumber })
            .ToDictionaryAsync(u => u.Id, ct);

        return request.Responses
            .Select(r =>
            {
                var donor = donors.GetValueOrDefault(r.DonorUserId);
                var person = people.GetValueOrDefault(r.DonorUserId);
                var distance = donor is null
                    ? 0
                    : GeoMath.DistanceKm(request.LocationLat, request.LocationLng, donor.LocationLat, donor.LocationLng);
                return new BloodResponderDto(
                    r.Id,
                    person?.FullName ?? string.Empty,
                    person?.PhoneNumber,
                    donor?.BloodType ?? string.Empty,
                    Math.Round(distance, 1),
                    r.Message,
                    r.CreatedAt);
            })
            .OrderBy(r => r.DistanceKm)
            .ToList();
    }

    /// <inheritdoc />
    public async Task CloseRequestAsync(string requesterId, int requestId, bool fulfilled, CancellationToken ct = default)
    {
        var request = await uow.Repository<BloodRequest>().Query()
                          .FirstOrDefaultAsync(r => r.Id == requestId && r.RequesterId == requesterId, ct)
                      ?? throw new NotFoundException("Blood request not found.");

        if (request.Status != BloodRequestStatus.Open)
        {
            throw new ConflictException("This request is already closed.");
        }

        request.Status = fulfilled ? BloodRequestStatus.Fulfilled : BloodRequestStatus.Cancelled;
        request.ClosedAt = time.GetUtcNow().UtcDateTime;
        await uow.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Available donors with a compatible type, past their waiting period, inside the radius, not the requester.
    /// A bounding box filters in SQL first; the exact distance is checked in memory (same approach as BE2-06).
    /// </summary>
    private async Task<List<(BloodDonor Donor, double DistanceKm)>> FindMatchingDonorsAsync(BloodRequest request, CancellationToken ct)
    {
        var donorTypes = BloodGroups.DonorsFor(request.BloodType).ToList();
        var lastAllowed = Today().AddDays(-options.DaysBetweenDonations);
        var (minLat, maxLat, minLng, maxLng) = GeoMath.BoundingBox(request.LocationLat, request.LocationLng, request.RadiusKm);

        var candidates = await uow.Repository<BloodDonor>().Query()
            .Where(d => d.IsAvailable
                        && d.UserId != request.RequesterId
                        && donorTypes.Contains(d.BloodType)
                        && (d.LastDonationDate == null || d.LastDonationDate <= lastAllowed)
                        && d.LocationLat >= minLat && d.LocationLat <= maxLat
                        && d.LocationLng >= minLng && d.LocationLng <= maxLng)
            .ToListAsync(ct);

        return candidates
            .Select(d => (Donor: d, DistanceKm: GeoMath.DistanceKm(request.LocationLat, request.LocationLng, d.LocationLat, d.LocationLng)))
            .Where(x => x.DistanceKm <= request.RadiusKm)
            .OrderBy(x => x.DistanceKm)
            .ToList();
    }

    private async Task<BloodDonor> RequireDonorAsync(string userId, CancellationToken ct) =>
        await uow.Repository<BloodDonor>().Query().FirstOrDefaultAsync(d => d.UserId == userId, ct)
        ?? throw new BusinessRuleException("Register as a blood donor first.");

    private static void RequireBloodType(string bloodType)
    {
        if (!BloodGroups.IsValid(bloodType))
        {
            throw new BusinessRuleException("Blood type must be one of A+, A-, B+, B-, AB+, AB-, O+, O-.");
        }
    }

    private DateOnly Today() => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

    private BloodDonorDto ToDto(BloodDonor d) => new(
        d.BloodType,
        d.Governorate,
        d.LocationLat,
        d.LocationLng,
        d.IsAvailable,
        d.LastDonationDate,
        d.LastDonationDate?.AddDays(options.DaysBetweenDonations));

    private static BloodRequestDto ToDto(BloodRequest r, int responses) => new(
        r.Id, r.BloodType, r.Units, r.HospitalName, r.Governorate, r.RadiusKm, r.Urgency, r.Note, r.Status,
        r.AlertedDonors, responses, r.CreatedAt);
}
