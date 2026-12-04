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

/// <summary>
/// A consultation as its patient sees it. <paramref name="ThreadId"/> is the session chat (BE3-05): join it on
/// /hubs/chat. <paramref name="ScheduledAt"/> is set for sessions.
/// </summary>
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
    DateTime? ScheduledAt,
    string? DoctorId,
    string? DoctorName,
    bool ShareHealthProfile,
    string? Summary,
    int? ThreadId,
    IReadOnlyList<AttachmentDto> Attachments,
    IReadOnlyList<AnswerDto> Answers);

/// <summary>A doctor's answer to a question.</summary>
public record AnswerDto(int Id, string DoctorId, string DoctorName, string Content, DateTime CreatedAt);

/// <summary>An attachment; download it from <paramref name="Url"/> with the access token.</summary>
public record AttachmentDto(int Id, string ContentType, string Url, DateTime UploadedAt);

/// <summary>A file uploaded with a consultation.</summary>
public record AttachmentUpload(Stream Content, string ContentType, long Length);

/// <summary>An attachment opened for download.</summary>
public record AttachmentFile(Stream Content, string ContentType);

/// <summary>The medical disclaimer the patient must accept before asking.</summary>
public record DisclaimerDto(string Text, string EmergencyNumber);

// ---- Doctor queue, answers, profiles and ratings (BE3-03) ----

/// <summary>A question waiting in a doctor's queue. The patient's name is "Anonymous" when they asked so.</summary>
public record DoctorQueueItemDto(
    int Id,
    string Specialty,
    string Title,
    string Symptoms,
    string PatientName,
    bool IsEmergency,
    int AttachmentCount,
    DateTime CreatedAt);

/// <summary>A consultation as a doctor sees it. The patient is "Anonymous" when they asked so.</summary>
public record DoctorConsultationDto(
    int Id,
    ConsultationKind Kind,
    string Specialty,
    string Title,
    string Symptoms,
    string PatientName,
    bool IsEmergency,
    ConsultationStatus Status,
    DateTime CreatedAt,
    DateTime? ScheduledAt,
    bool HealthProfileShared,
    string? Summary,
    int? ThreadId,
    IReadOnlyList<AttachmentDto> Attachments,
    IReadOnlyList<AnswerDto> Answers);

/// <summary>Body of a doctor's answer.</summary>
public record AnswerRequest(string Content);

/// <summary>A doctor's public profile with their rating.</summary>
public record DoctorProfileDto(
    string UserId,
    string Name,
    string Specialty,
    int? ExperienceYears,
    bool IsVerified,
    double? AverageRating,
    int RatingsCount,
    int AnsweredCount);

/// <summary>A patient's 1–5 rating of the doctor who handled their consultation.</summary>
public record RateDoctorRequest(int Rating);

// ---- Availability slots and booking (BE3-04) ----

/// <summary>A doctor offers a slot. <paramref name="StartsAt"/> is UTC; the duration is 15 to 120 minutes.</summary>
public record CreateSlotRequest(DateTime StartsAt, int DurationMinutes);

/// <summary>A slot as the doctor sees it.</summary>
public record SlotDto(int Id, DateTime StartsAt, DateTime EndsAt, bool IsBooked, int? ConsultationId);

/// <summary>A free slot as patients see it.</summary>
public record AvailableSlotDto(int Id, string DoctorId, string DoctorName, string Specialty, DateTime StartsAt, DateTime EndsAt);

/// <summary>A patient books a slot. <paramref name="AcceptDisclaimer"/> must be true, as for questions.</summary>
public record BookSessionRequest(
    string Title,
    string Symptoms,
    int? DependentId,
    bool AcceptDisclaimer);

/// <summary>Result of booking. Show <paramref name="EmergencyMessage"/> first when <paramref name="IsEmergency"/> is true.</summary>
public record BookSessionResult(int ConsultationId, int SlotId, DateTime StartsAt, DateTime EndsAt, bool IsEmergency, string? EmergencyMessage);

// ---- Session chat, summary and health profile sharing (BE3-05) ----

/// <summary>The doctor completes a session with a summary for the patient.</summary>
public record CompleteSessionRequest(string Summary);

/// <summary>The patient turns health profile sharing on or off for one consultation.</summary>
public record ShareHealthProfileRequest(bool Share);

/// <summary>The patient's health profile as the doctor in charge sees it, when shared.</summary>
public record SharedHealthProfileDto(string? BloodType, string? ChronicConditions, string? CurrentMedications);
