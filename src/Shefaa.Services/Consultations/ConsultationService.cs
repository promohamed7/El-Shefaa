using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Constants;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Consultations;

/// <summary>Rules for consultation attachments: photos or PDF reports, up to 10 MB, at most 5 per consultation.</summary>
public static class AttachmentRules
{
    public const long MaxBytes = 10 * 1024 * 1024;

    public const int MaxPerConsultation = 5;

    private static readonly Dictionary<string, string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["application/pdf"] = ".pdf",
    };

    public static string ExtensionFor(string contentType) => Extensions[contentType];

    /// <summary>Returns an error message, or null when the file is acceptable.</summary>
    public static string? Validate(string contentType, long length)
    {
        if (!Extensions.ContainsKey(contentType)) return "Only JPEG, PNG, WebP images or PDF files are accepted.";
        if (length <= 0) return "The file is empty.";
        if (length > MaxBytes) return "The file must be 10 MB or smaller.";
        return null;
    }
}

/// <summary>Patients ask free medical questions and manage them (BE3-01).</summary>
public interface IConsultationService
{
    /// <summary>The disclaimer shown before asking.</summary>
    DisclaimerDto GetDisclaimer();

    /// <summary>
    /// Asks a question. Rejects it when the disclaimer was not accepted, the specialty is unknown or the dependent is
    /// not the caller's. Emergency keywords do not block the question, but the result carries the emergency warning.
    /// </summary>
    Task<CreateConsultationResult> CreateAsync(string patientId, CreateConsultationRequest request, CancellationToken ct = default);

    /// <summary>The caller's consultations, newest first.</summary>
    Task<IReadOnlyList<ConsultationDto>> ListMineAsync(string patientId, ConsultationStatus? status, CancellationToken ct = default);

    /// <summary>One of the caller's consultations. 404 for anyone else's.</summary>
    Task<ConsultationDto> GetMineAsync(string patientId, int consultationId, CancellationToken ct = default);

    /// <summary>The patient closes an open or answered question. 409 when it is already closed.</summary>
    Task CloseAsync(string patientId, int consultationId, CancellationToken ct = default);

    /// <summary>Adds a private file to one of the caller's questions that is still open or answered.</summary>
    Task<AttachmentDto> AddAttachmentAsync(string patientId, int consultationId, AttachmentUpload upload, CancellationToken ct = default);

    /// <summary>Opens an attachment for a user who may see the consultation. 404 otherwise.</summary>
    Task<AttachmentFile> OpenAttachmentAsync(string userId, int consultationId, int attachmentId, CancellationToken ct = default);
}

/// <inheritdoc />
public class ConsultationService(IUnitOfWork uow, IFileStorage storage, TimeProvider time) : IConsultationService
{
    /// <summary>Shown before a question is asked; the patient must accept it.</summary>
    public const string DisclaimerText =
        "Shefaa consultations are free general medical advice from volunteer doctors. They are not a diagnosis, "
        + "a prescription or a replacement for a visit to a doctor. In an emergency call the ambulance on "
        + EmergencyDetector.AmbulanceNumber + ". "
        + "الاستشارات على شفاء نصائح طبية عامة مجانية من أطباء متطوعين، وليست تشخيصاً أو وصفة طبية ولا تغني عن زيارة الطبيب. "
        + "في الحالات الطارئة اتصل بالإسعاف على " + EmergencyDetector.AmbulanceNumber + ".";

    /// <inheritdoc />
    public DisclaimerDto GetDisclaimer() => new(DisclaimerText, EmergencyDetector.AmbulanceNumber);

    /// <inheritdoc />
    public async Task<CreateConsultationResult> CreateAsync(string patientId, CreateConsultationRequest request, CancellationToken ct = default)
    {
        if (!request.AcceptDisclaimer)
        {
            throw new BusinessRuleException("You must accept the medical disclaimer before asking a question.");
        }

        var specialty = Specialties.Normalize(request.Specialty)
                        ?? throw new BusinessRuleException("Unknown specialty.");

        if (request.DependentId is not null)
        {
            var ownsDependent = await uow.Repository<Dependent>().Query()
                .AnyAsync(d => d.Id == request.DependentId && d.UserId == patientId, ct);
            if (!ownsDependent)
            {
                throw new NotFoundException("Dependent not found.");
            }
        }

        var title = InputSanitizer.Clean(request.Title) ?? string.Empty;
        var symptoms = InputSanitizer.Clean(request.Symptoms) ?? string.Empty;
        if (title.Length == 0 || symptoms.Length == 0)
        {
            throw new BusinessRuleException("Title and symptoms are required.");
        }

        var warningSigns = EmergencyDetector.Find($"{title}\n{symptoms}");

        var consultation = new Consultation
        {
            PatientId = patientId,
            DependentId = request.DependentId,
            Kind = ConsultationKind.Question,
            Specialty = specialty,
            Title = title,
            Symptoms = symptoms,
            IsAnonymous = request.IsAnonymous,
            IsEmergency = warningSigns.Count > 0,
            Status = ConsultationStatus.Open,
            CreatedAt = time.GetUtcNow().UtcDateTime,
        };

        await uow.Repository<Consultation>().AddAsync(consultation, ct);
        await uow.SaveChangesAsync(ct);

        return new CreateConsultationResult(
            ToDto(consultation),
            consultation.IsEmergency,
            consultation.IsEmergency ? EmergencyDetector.EmergencyMessage : null,
            warningSigns);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ConsultationDto>> ListMineAsync(string patientId, ConsultationStatus? status, CancellationToken ct = default)
    {
        var query = uow.Repository<Consultation>().Query()
            .Include(c => c.Attachments)
            .Where(c => c.PatientId == patientId);

        if (status is not null)
        {
            query = query.Where(c => c.Status == status);
        }

        var rows = await query.OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<ConsultationDto> GetMineAsync(string patientId, int consultationId, CancellationToken ct = default)
        => ToDto(await LoadOwnAsync(patientId, consultationId, ct));

    /// <inheritdoc />
    public async Task CloseAsync(string patientId, int consultationId, CancellationToken ct = default)
    {
        var consultation = await LoadOwnAsync(patientId, consultationId, ct);

        if (consultation.Kind != ConsultationKind.Question
            || consultation.Status is not (ConsultationStatus.Open or ConsultationStatus.Answered))
        {
            throw new ConflictException("Only an open or answered question can be closed.");
        }

        consultation.Status = ConsultationStatus.Closed;
        consultation.ClosedAt = time.GetUtcNow().UtcDateTime;
        await uow.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<AttachmentDto> AddAttachmentAsync(string patientId, int consultationId, AttachmentUpload upload, CancellationToken ct = default)
    {
        var error = AttachmentRules.Validate(upload.ContentType, upload.Length);
        if (error is not null)
        {
            throw new BusinessRuleException(error);
        }

        var consultation = await LoadOwnAsync(patientId, consultationId, ct);

        if (consultation.Status is ConsultationStatus.Closed or ConsultationStatus.Completed or ConsultationStatus.Cancelled)
        {
            throw new ConflictException("Files cannot be added to a closed consultation.");
        }

        if (consultation.Attachments.Count >= AttachmentRules.MaxPerConsultation)
        {
            throw new BusinessRuleException($"A consultation can have at most {AttachmentRules.MaxPerConsultation} files.");
        }

        var key = await storage.SavePrivateAsync(upload.Content, AttachmentRules.ExtensionFor(upload.ContentType), ct);
        var attachment = new ConsultationAttachment
        {
            ConsultationId = consultation.Id,
            FileKey = key,
            ContentType = upload.ContentType.ToLowerInvariant(),
            UploadedAt = time.GetUtcNow().UtcDateTime,
        };

        try
        {
            consultation.Attachments.Add(attachment);
            await uow.SaveChangesAsync(ct);
        }
        catch
        {
            // Do not leave an orphan file when the row cannot be saved.
            await storage.DeletePrivateAsync(key, CancellationToken.None);
            throw;
        }

        return ToDto(attachment);
    }

    /// <inheritdoc />
    public async Task<AttachmentFile> OpenAttachmentAsync(string userId, int consultationId, int attachmentId, CancellationToken ct = default)
    {
        var consultation = await uow.Repository<Consultation>().Query()
                               .FirstOrDefaultAsync(c => c.Id == consultationId, ct)
                           ?? throw new NotFoundException("Attachment not found.");

        if (!await CanViewAsync(userId, consultation, ct))
        {
            throw new NotFoundException("Attachment not found.");
        }

        var attachment = await uow.Repository<ConsultationAttachment>().Query()
                             .FirstOrDefaultAsync(a => a.Id == attachmentId && a.ConsultationId == consultationId, ct)
                         ?? throw new NotFoundException("Attachment not found.");

        var stream = await storage.OpenPrivateReadAsync(attachment.FileKey, ct)
                     ?? throw new NotFoundException("Attachment not found.");

        return new AttachmentFile(stream, attachment.ContentType);
    }

    /// <summary>Who may see a consultation and its files. The patient always may.</summary>
    private Task<bool> CanViewAsync(string userId, Consultation consultation, CancellationToken ct)
        => Task.FromResult(consultation.PatientId == userId);

    private async Task<Consultation> LoadOwnAsync(string patientId, int consultationId, CancellationToken ct)
        => await uow.Repository<Consultation>().Query()
               .Include(c => c.Attachments)
               .FirstOrDefaultAsync(c => c.Id == consultationId && c.PatientId == patientId, ct)
           ?? throw new NotFoundException("Consultation not found.");

    internal static ConsultationDto ToDto(Consultation c) => new(
        c.Id,
        c.Kind,
        c.Specialty,
        c.Title,
        c.Symptoms,
        c.IsAnonymous,
        c.IsEmergency,
        c.DependentId,
        c.Status,
        c.CreatedAt,
        c.Attachments.OrderBy(a => a.Id).Select(ToDto).ToList());

    internal static AttachmentDto ToDto(ConsultationAttachment a) =>
        new(a.Id, a.ContentType, $"/api/consultations/{a.ConsultationId}/attachments/{a.Id}", a.UploadedAt);
}
