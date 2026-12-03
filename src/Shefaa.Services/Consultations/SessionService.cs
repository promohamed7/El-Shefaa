using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;
using Shefaa.Services.Notifications;

namespace Shefaa.Services.Consultations;

/// <summary>Doctors offer availability slots and patients book them as consultation sessions (BE3-04).</summary>
public interface ISessionService
{
    /// <summary>A verified doctor offers a slot in the future (up to 60 days ahead) that does not overlap their other slots.</summary>
    Task<SlotDto> CreateSlotAsync(string doctorId, CreateSlotRequest request, CancellationToken ct = default);

    /// <summary>The doctor removes one of their slots. 409 when it is booked.</summary>
    Task DeleteSlotAsync(string doctorId, int slotId, CancellationToken ct = default);

    /// <summary>The doctor's slots from now on (or from <paramref name="from"/>), earliest first.</summary>
    Task<IReadOnlyList<SlotDto>> ListMySlotsAsync(string doctorId, DateTime? from, CancellationToken ct = default);

    /// <summary>Free future slots of verified doctors, optionally of one doctor or one specialty, earliest first.</summary>
    Task<IReadOnlyList<AvailableSlotDto>> ListAvailableAsync(string? doctorId, string? specialty, CancellationToken ct = default);

    /// <summary>
    /// Books a free slot: the slot is held and a session consultation is created with the doctor in charge, in one
    /// save. The doctor is notified. 409 when the slot was just taken.
    /// </summary>
    Task<BookSessionResult> BookAsync(string patientId, int slotId, BookSessionRequest request, CancellationToken ct = default);

    /// <summary>The patient or the doctor cancels a booked session before it starts. The slot becomes free again and the other side is notified.</summary>
    Task CancelAsync(string userId, int consultationId, CancellationToken ct = default);

    /// <summary>
    /// The doctor completes a booked session with a summary for the patient (BE3-05). The session chat becomes
    /// read-only and the patient is notified.
    /// </summary>
    Task CompleteAsync(string doctorId, int consultationId, string summary, CancellationToken ct = default);
}

/// <inheritdoc />
public class SessionService(
    IUnitOfWork uow,
    UserManager<ApplicationUser> users,
    INotificationService notifications,
    TimeProvider time) : ISessionService
{
    public const int MinMinutes = 15;
    public const int MaxMinutes = 120;
    public const int MaxDaysAhead = 60;

    /// <inheritdoc />
    public async Task<SlotDto> CreateSlotAsync(string doctorId, CreateSlotRequest request, CancellationToken ct = default)
    {
        await DoctorAccess.RequireVerifiedAsync(uow, doctorId, ct);

        if (request.DurationMinutes is < MinMinutes or > MaxMinutes)
        {
            throw new BusinessRuleException($"A slot lasts {MinMinutes} to {MaxMinutes} minutes.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        var startsAt = DateTime.SpecifyKind(request.StartsAt, DateTimeKind.Utc);
        if (startsAt <= now)
        {
            throw new BusinessRuleException("A slot must start in the future.");
        }

        if (startsAt > now.AddDays(MaxDaysAhead))
        {
            throw new BusinessRuleException($"Slots can be offered at most {MaxDaysAhead} days ahead.");
        }

        var endsAt = startsAt.AddMinutes(request.DurationMinutes);
        var overlaps = await uow.Repository<AvailabilitySlot>().Query()
            .AnyAsync(s => s.DoctorId == doctorId && s.StartsAt < endsAt && startsAt < s.EndsAt, ct);
        if (overlaps)
        {
            throw new ConflictException("This time overlaps another of your slots.");
        }

        var slot = new AvailabilitySlot
        {
            DoctorId = doctorId,
            StartsAt = startsAt,
            EndsAt = endsAt,
            IsBooked = false,
            CreatedAt = now,
        };
        await uow.Repository<AvailabilitySlot>().AddAsync(slot, ct);
        await uow.SaveChangesAsync(ct);

        return new SlotDto(slot.Id, slot.StartsAt, slot.EndsAt, slot.IsBooked, null);
    }

    /// <inheritdoc />
    public async Task DeleteSlotAsync(string doctorId, int slotId, CancellationToken ct = default)
    {
        var slot = await uow.Repository<AvailabilitySlot>().Query()
                       .FirstOrDefaultAsync(s => s.Id == slotId && s.DoctorId == doctorId, ct)
                   ?? throw new NotFoundException("Slot not found.");

        if (slot.IsBooked)
        {
            throw new ConflictException("A booked slot cannot be removed. Cancel the session instead.");
        }

        uow.Repository<AvailabilitySlot>().Remove(slot);
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SlotDto>> ListMySlotsAsync(string doctorId, DateTime? from, CancellationToken ct = default)
    {
        var since = from is null ? time.GetUtcNow().UtcDateTime : DateTime.SpecifyKind(from.Value, DateTimeKind.Utc);

        var slots = await uow.Repository<AvailabilitySlot>().Query()
            .Where(s => s.DoctorId == doctorId && s.EndsAt > since)
            .OrderBy(s => s.StartsAt)
            .ToListAsync(ct);

        var slotIds = slots.Select(s => (int?)s.Id).ToList();
        var bookings = await uow.Repository<Consultation>().Query()
            .Where(c => slotIds.Contains(c.SlotId))
            .Select(c => new { c.SlotId, c.Id })
            .ToListAsync(ct);

        return slots.Select(s => new SlotDto(
            s.Id, s.StartsAt, s.EndsAt, s.IsBooked,
            bookings.FirstOrDefault(b => b.SlotId == s.Id)?.Id)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AvailableSlotDto>> ListAvailableAsync(string? doctorId, string? specialty, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var doctors = uow.Repository<DoctorProfile>().Query().Where(d => d.IsVerified);

        if (!string.IsNullOrWhiteSpace(doctorId))
        {
            doctors = doctors.Where(d => d.UserId == doctorId);
        }

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var name = Specialties.Normalize(specialty) ?? specialty.Trim();
            doctors = doctors.Where(d => d.Specialty == name);
        }

        var rows = await uow.Repository<AvailabilitySlot>().Query()
            .Where(s => !s.IsBooked && s.StartsAt > now)
            .Join(doctors, s => s.DoctorId, d => d.UserId, (s, d) => new { Slot = s, d.Specialty })
            .OrderBy(x => x.Slot.StartsAt)
            .Take(200)
            .ToListAsync(ct);

        var names = await UserNames.LoadAsync(users, rows.Select(r => r.Slot.DoctorId), ct);

        return rows.Select(r => new AvailableSlotDto(
            r.Slot.Id,
            r.Slot.DoctorId,
            names.GetValueOrDefault(r.Slot.DoctorId, string.Empty),
            r.Specialty,
            r.Slot.StartsAt,
            r.Slot.EndsAt)).ToList();
    }

    /// <inheritdoc />
    public async Task<BookSessionResult> BookAsync(string patientId, int slotId, BookSessionRequest request, CancellationToken ct = default)
    {
        var details = await ConsultationRules.ValidateRequestAsync(
            uow, patientId, request.AcceptDisclaimer, request.Title, request.Symptoms, request.DependentId, ct);

        var slot = await uow.Repository<AvailabilitySlot>().Query()
                       .FirstOrDefaultAsync(s => s.Id == slotId, ct)
                   ?? throw new NotFoundException("Slot not found.");

        if (slot.DoctorId == patientId)
        {
            throw new BusinessRuleException("You cannot book your own slot.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        if (slot.IsBooked || slot.StartsAt <= now)
        {
            throw new ConflictException("This slot is no longer available.");
        }

        var doctor = await uow.Repository<DoctorProfile>().Query()
                         .FirstOrDefaultAsync(d => d.UserId == slot.DoctorId && d.IsVerified, ct)
                     ?? throw new NotFoundException("Slot not found.");

        var consultation = new Consultation
        {
            PatientId = patientId,
            DependentId = request.DependentId,
            Kind = ConsultationKind.Session,
            Specialty = doctor.Specialty,
            Title = details.Title,
            Symptoms = details.Symptoms,
            IsAnonymous = false,
            IsEmergency = details.WarningSigns.Count > 0,
            Status = ConsultationStatus.Booked,
            DoctorId = slot.DoctorId,
            SlotId = slot.Id,
            ScheduledAt = slot.StartsAt,
            CreatedAt = now,
        };

        slot.IsBooked = true;
        await uow.Repository<Consultation>().AddAsync(consultation, ct);

        // BE3-05: the session chat opens with the booking, on BE2's chat hub.
        await uow.Repository<ChatThread>().AddAsync(new ChatThread { Consultation = consultation, CreatedAt = now }, ct);

        // IsBooked is a concurrency token: when two patients book the same slot at once, the second save fails.
        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("This slot was just booked by someone else.");
        }

        await notifications.NotifyAsync(new NotificationMessage(
            slot.DoctorId,
            NotificationType.SessionBooked,
            "New session booked",
            $"A patient booked your slot on {slot.StartsAt:yyyy-MM-dd HH:mm} UTC: \"{consultation.Title}\".",
            $"/doctor/consultations/{consultation.Id}"), ct);

        return new BookSessionResult(
            consultation.Id,
            slot.Id,
            slot.StartsAt,
            slot.EndsAt,
            consultation.IsEmergency,
            consultation.IsEmergency ? EmergencyDetector.EmergencyMessage : null);
    }

    /// <inheritdoc />
    public async Task CancelAsync(string userId, int consultationId, CancellationToken ct = default)
    {
        var consultation = await uow.Repository<Consultation>().Query()
                               .FirstOrDefaultAsync(c => c.Id == consultationId
                                                         && c.Kind == ConsultationKind.Session
                                                         && (c.PatientId == userId || c.DoctorId == userId), ct)
                           ?? throw new NotFoundException("Session not found.");

        if (consultation.Status != ConsultationStatus.Booked)
        {
            throw new ConflictException("Only a booked session can be cancelled.");
        }

        if (consultation.ScheduledAt <= time.GetUtcNow().UtcDateTime)
        {
            throw new BusinessRuleException("A session that has started cannot be cancelled.");
        }

        if (consultation.SlotId is not null)
        {
            var slot = await uow.Repository<AvailabilitySlot>().GetByIdAsync(consultation.SlotId.Value, ct);
            if (slot is not null)
            {
                slot.IsBooked = false;
            }
        }

        consultation.Status = ConsultationStatus.Cancelled;
        consultation.SlotId = null;
        consultation.ClosedAt = time.GetUtcNow().UtcDateTime;
        await uow.SaveChangesAsync(ct);

        var byPatient = consultation.PatientId == userId;
        await notifications.NotifyAsync(new NotificationMessage(
            byPatient ? consultation.DoctorId! : consultation.PatientId,
            NotificationType.SessionCancelled,
            "Session cancelled",
            byPatient
                ? $"The patient cancelled the session on {consultation.ScheduledAt:yyyy-MM-dd HH:mm} UTC. The slot is free again."
                : $"The doctor cancelled your session on {consultation.ScheduledAt:yyyy-MM-dd HH:mm} UTC. You can book another slot.",
            byPatient ? $"/doctor/consultations/{consultation.Id}" : $"/consultations/{consultation.Id}"), ct);
    }

    /// <inheritdoc />
    public async Task CompleteAsync(string doctorId, int consultationId, string summary, CancellationToken ct = default)
    {
        var text = InputSanitizer.Clean(summary) ?? string.Empty;
        if (text.Length == 0)
        {
            throw new BusinessRuleException("Write a short summary for the patient.");
        }

        if (text.Length > 4000)
        {
            throw new BusinessRuleException("The summary can be at most 4000 characters.");
        }

        var consultation = await uow.Repository<Consultation>().Query()
                               .FirstOrDefaultAsync(c => c.Id == consultationId
                                                         && c.Kind == ConsultationKind.Session
                                                         && c.DoctorId == doctorId, ct)
                           ?? throw new NotFoundException("Session not found.");

        if (consultation.Status != ConsultationStatus.Booked)
        {
            throw new ConflictException("Only a booked session can be completed.");
        }

        consultation.Status = ConsultationStatus.Completed;
        consultation.Summary = text;
        consultation.ClosedAt = time.GetUtcNow().UtcDateTime;
        await uow.SaveChangesAsync(ct);

        await notifications.NotifyAsync(new NotificationMessage(
            consultation.PatientId,
            NotificationType.SessionCompleted,
            "Your session summary is ready",
            $"The doctor completed your session \"{consultation.Title}\" and wrote a summary. You can rate the doctor now.",
            $"/consultations/{consultation.Id}"), ct);
    }
}
