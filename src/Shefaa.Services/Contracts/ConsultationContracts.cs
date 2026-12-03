using Shefaa.Core.Enums;

namespace Shefaa.Services.Contracts;

// ---- Consultations (BE3-01) ----

/// <summary>
/// A new medical question. <paramref name="AcceptDisclaimer"/> must be true: the patient confirms they read that
/// online answers are not a diagnosis and do not replace a visit.
/// </summary>
public record CreateConsultationRequest(
    string Specialty,
    string Title,
    string Symptoms,
    bool IsAnonymous,
    int? DependentId,
    bool AcceptDisclaimer);

/// <summary>Result of asking a question. When <paramref name="IsEmergency"/> is true, show <paramref name="EmergencyMessage"/> first.</summary>
public record CreateConsultationResult(
    ConsultationDto Consultation,
    bool IsEmergency,
    string? EmergencyMessage,
    IReadOnlyList<string> WarningSigns);

/// <summary>A consultation as its patient sees it.</summary>
public record ConsultationDto(
    int Id,
    ConsultationKind Kind,
    string Specialty,
    string Title,
    string Symptoms,
    bool IsAnonymous,
    bool IsEmergency,
    int? DependentId,
    ConsultationStatus Status,
    DateTime CreatedAt,
    IReadOnlyList<AttachmentDto> Attachments);

/// <summary>An attachment; download it from <paramref name="Url"/> with the access token.</summary>
public record AttachmentDto(int Id, string ContentType, string Url, DateTime UploadedAt);

/// <summary>A file uploaded with a consultation.</summary>
public record AttachmentUpload(Stream Content, string ContentType, long Length);

/// <summary>An attachment opened for download.</summary>
public record AttachmentFile(Stream Content, string ContentType);

/// <summary>The medical disclaimer the patient must accept before asking.</summary>
public record DisclaimerDto(string Text, string EmergencyNumber);
