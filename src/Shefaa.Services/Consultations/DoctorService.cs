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

/// <summary>The doctor's side of consultations and the public doctor profiles (BE3-03).</summary>
public interface IDoctorService
{
    /// <summary>
    /// Open questions of the doctor's specialty that nobody has taken yet, emergencies first, then oldest first.
    /// Only verified doctors have a queue (403 otherwise). The doctor's own questions are left out.
    /// </summary>
    Task<IReadOnlyList<DoctorQueueItemDto>> GetQueueAsync(string doctorId, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Consultations the doctor is in charge of (answered questions and booked sessions), newest first.</summary>
    Task<IReadOnlyList<DoctorConsultationDto>> ListMineAsync(string doctorId, ConsultationStatus? status, CancellationToken ct = default);

    /// <summary>One consultation the doctor may see: in their queue or in their charge. 404 otherwise.</summary>
    Task<DoctorConsultationDto> GetAsync(string doctorId, int consultationId, CancellationToken ct = default);

    /// <summary>
    /// Answers a question. The first answer takes the question (the doctor is put in charge and the status becomes
    /// Answered); later answers are follow-ups by the same doctor only. The patient is notified.
    /// </summary>
    Task<AnswerDto> AnswerAsync(string doctorId, int consultationId, string content, CancellationToken ct = default);

    /// <summary>Verified doctors, optionally of one specialty, best rated first.</summary>
    Task<IReadOnlyList<DoctorProfileDto>> ListDoctorsAsync(string? specialty, CancellationToken ct = default);

    /// <summary>One doctor's public profile with rating and number of answered consultations. 404 when not a doctor.</summary>
    Task<DoctorProfileDto> GetProfileAsync(string doctorUserId, CancellationToken ct = default);
}

/// <inheritdoc />
public class DoctorService(
    IUnitOfWork uow,
    UserManager<ApplicationUser> users,
    INotificationService notifications,
    TimeProvider time) : IDoctorService
{
    private const int MaxPageSize = 50;
    private const int MaxAnswerLength = 4000;
    private const string Anonymous = "Anonymous";

    /// <inheritdoc />
    public async Task<IReadOnlyList<DoctorQueueItemDto>> GetQueueAsync(string doctorId, int page, int pageSize, CancellationToken ct = default)
    {
        var doctor = await VerifiedDoctorAsync(doctorId, ct);
        var size = Math.Clamp(pageSize, 1, MaxPageSize);

        var rows = await uow.Repository<Consultation>().Query()
            .Where(c => c.Kind == ConsultationKind.Question
                        && c.Status == ConsultationStatus.Open
                        && c.DoctorId == null
                        && c.Specialty == doctor.Specialty
                        && c.PatientId != doctorId)
            .OrderByDescending(c => c.IsEmergency)
            .ThenBy(c => c.CreatedAt)
            .Skip((Math.Max(page, 1) - 1) * size)
            .Take(size)
            .Select(c => new
            {
                c.Id, c.Specialty, c.Title, c.Symptoms, c.PatientId, c.IsAnonymous, c.IsEmergency, c.CreatedAt,
                Attachments = c.Attachments.Count,
            })
            .ToListAsync(ct);

        var names = await UserNames.LoadAsync(users, rows.Where(r => !r.IsAnonymous).Select(r => r.PatientId), ct);

        return rows.Select(r => new DoctorQueueItemDto(
            r.Id,
            r.Specialty,
            r.Title,
            r.Symptoms,
            r.IsAnonymous ? Anonymous : names.GetValueOrDefault(r.PatientId, string.Empty),
            r.IsEmergency,
            r.Attachments,
            r.CreatedAt)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DoctorConsultationDto>> ListMineAsync(string doctorId, ConsultationStatus? status, CancellationToken ct = default)
    {
        var query = uow.Repository<Consultation>().Query()
            .Include(c => c.Attachments)
            .Include(c => c.Answers)
            .Where(c => c.DoctorId == doctorId);

        if (status is not null)
        {
            query = query.Where(c => c.Status == status);
        }

        var rows = await query.OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return await ToDtosAsync(rows, ct);
    }

    /// <inheritdoc />
    public async Task<DoctorConsultationDto> GetAsync(string doctorId, int consultationId, CancellationToken ct = default)
    {
        var consultation = await LoadVisibleAsync(doctorId, consultationId, ct);
        return (await ToDtosAsync([consultation], ct))[0];
    }

    /// <inheritdoc />
    public async Task<AnswerDto> AnswerAsync(string doctorId, int consultationId, string content, CancellationToken ct = default)
    {
        var text = InputSanitizer.Clean(content) ?? string.Empty;
        if (text.Length == 0)
        {
            throw new BusinessRuleException("An answer cannot be empty.");
        }

        if (text.Length > MaxAnswerLength)
        {
            throw new BusinessRuleException($"An answer can be at most {MaxAnswerLength} characters.");
        }

        var consultation = await LoadVisibleAsync(doctorId, consultationId, ct);

        if (consultation.Kind != ConsultationKind.Question)
        {
            throw new BusinessRuleException("Sessions are answered in the session chat.");
        }

        if (consultation.Status is not (ConsultationStatus.Open or ConsultationStatus.Answered))
        {
            throw new ConflictException("This question is closed.");
        }

        if (consultation.DoctorId is not null && consultation.DoctorId != doctorId)
        {
            throw new ConflictException("Another doctor is already answering this question.");
        }

        var answer = new ConsultationAnswer
        {
            ConsultationId = consultation.Id,
            DoctorId = doctorId,
            Content = text,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };

        consultation.DoctorId = doctorId;
        consultation.Status = ConsultationStatus.Answered;
        consultation.Answers.Add(answer);

        // DoctorId is a concurrency token: when two doctors take the same question at the same moment,
        // the second save finds DoctorId already set and fails, so only one doctor is put in charge.
        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Another doctor has just taken this question.");
        }

        var names = await UserNames.LoadAsync(users, [doctorId], ct);
        var doctorName = names.GetValueOrDefault(doctorId, string.Empty);

        await notifications.NotifyAsync(new NotificationMessage(
            consultation.PatientId,
            NotificationType.ConsultationAnswered,
            "A doctor answered your question",
            $"Dr. {doctorName} answered \"{consultation.Title}\".",
            $"/consultations/{consultation.Id}"), ct);

        return new AnswerDto(answer.Id, doctorId, doctorName, answer.Content, answer.CreatedAt);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DoctorProfileDto>> ListDoctorsAsync(string? specialty, CancellationToken ct = default)
    {
        var doctors = uow.Repository<DoctorProfile>().Query().Where(d => d.IsVerified);

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var name = Specialties.Normalize(specialty) ?? specialty.Trim();
            doctors = doctors.Where(d => d.Specialty == name);
        }

        var profiles = await doctors.ToListAsync(ct);
        var result = await ToProfilesAsync(profiles, ct);
        return result
            .OrderByDescending(p => p.AverageRating ?? 0)
            .ThenByDescending(p => p.AnsweredCount)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<DoctorProfileDto> GetProfileAsync(string doctorUserId, CancellationToken ct = default)
    {
        var profile = await uow.Repository<DoctorProfile>().Query()
                          .FirstOrDefaultAsync(d => d.UserId == doctorUserId, ct)
                      ?? throw new NotFoundException("Doctor not found.");

        return (await ToProfilesAsync([profile], ct))[0];
    }

    private async Task<DoctorProfile> VerifiedDoctorAsync(string doctorId, CancellationToken ct)
    {
        var doctor = await uow.Repository<DoctorProfile>().Query().FirstOrDefaultAsync(d => d.UserId == doctorId, ct);
        if (doctor is null || !doctor.IsVerified)
        {
            throw new ForbiddenException("Only verified doctors can do this. Submit your documents for verification first.");
        }

        return doctor;
    }

    /// <summary>A consultation in the doctor's charge, or an open question of their specialty. 404 otherwise.</summary>
    private async Task<Consultation> LoadVisibleAsync(string doctorId, int consultationId, CancellationToken ct)
    {
        var doctor = await VerifiedDoctorAsync(doctorId, ct);

        return await uow.Repository<Consultation>().Query()
                   .Include(c => c.Attachments)
                   .Include(c => c.Answers)
                   .FirstOrDefaultAsync(c => c.Id == consultationId
                                             && c.PatientId != doctorId
                                             && (c.DoctorId == doctorId
                                                 || (c.DoctorId == null
                                                     && c.Kind == ConsultationKind.Question
                                                     && c.Status == ConsultationStatus.Open
                                                     && c.Specialty == doctor.Specialty)), ct)
               ?? throw new NotFoundException("Consultation not found.");
    }

    private async Task<List<DoctorConsultationDto>> ToDtosAsync(List<Consultation> rows, CancellationToken ct)
    {
        var ids = rows.Where(c => !c.IsAnonymous).Select(c => c.PatientId)
            .Concat(rows.SelectMany(c => c.Answers.Select(a => a.DoctorId)));
        var names = await UserNames.LoadAsync(users, ids, ct);

        return rows.Select(c => new DoctorConsultationDto(
            c.Id,
            c.Kind,
            c.Specialty,
            c.Title,
            c.Symptoms,
            c.IsAnonymous ? Anonymous : names.GetValueOrDefault(c.PatientId, string.Empty),
            c.IsEmergency,
            c.Status,
            c.CreatedAt,
            c.Attachments.OrderBy(a => a.Id).Select(ConsultationService.ToDto).ToList(),
            c.Answers.OrderBy(a => a.Id).Select(a => ConsultationService.ToDto(a, names)).ToList())).ToList();
    }

    private async Task<List<DoctorProfileDto>> ToProfilesAsync(List<DoctorProfile> profiles, CancellationToken ct)
    {
        var ids = profiles.Select(p => p.UserId).ToList();
        var names = await UserNames.LoadAsync(users, ids, ct);

        // Ratings from consultations only, so the doctor's score reflects their medical help.
        var ratings = await uow.Repository<Review>().Query()
            .Where(r => r.ConsultationId != null && ids.Contains(r.RevieweeId))
            .GroupBy(r => r.RevieweeId)
            .Select(g => new { DoctorId = g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToListAsync(ct);

        var answered = await uow.Repository<Consultation>().Query()
            .Where(c => c.DoctorId != null && ids.Contains(c.DoctorId)
                        && (c.Status == ConsultationStatus.Answered || c.Status == ConsultationStatus.Closed
                            || c.Status == ConsultationStatus.Completed))
            .GroupBy(c => c.DoctorId!)
            .Select(g => new { DoctorId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return profiles.Select(p =>
        {
            var rating = ratings.FirstOrDefault(r => r.DoctorId == p.UserId);
            return new DoctorProfileDto(
                p.UserId,
                names.GetValueOrDefault(p.UserId, string.Empty),
                p.Specialty,
                p.ExperienceYears,
                p.IsVerified,
                rating is null ? null : Math.Round(rating.Average, 1),
                rating?.Count ?? 0,
                answered.FirstOrDefault(a => a.DoctorId == p.UserId)?.Count ?? 0);
        }).ToList();
    }
}
