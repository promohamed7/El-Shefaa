using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Enums;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;
using Shefaa.Services.Contracts;

namespace Shefaa.Services.Consultations;

/// <summary>
/// The one place that turns consultations into DTOs and decides which consultations a doctor may see (BE3).
/// Patient and doctor services both use it, so the two views and the access rule cannot drift apart.
/// </summary>
public static class ConsultationMapper
{
    /// <summary>Name shown to doctors for a patient who asked anonymously.</summary>
    public const string Anonymous = "Anonymous";

    /// <summary>
    /// Consultations a doctor may see: the ones in their charge, and open questions of their specialty that nobody took
    /// yet (the queue). Never their own.
    /// </summary>
    public static Expression<Func<Consultation, bool>> VisibleToDoctor(string doctorId, string specialty) =>
        c => c.PatientId != doctorId
             && (c.DoctorId == doctorId
                 || (c.DoctorId == null
                     && c.Kind == ConsultationKind.Question
                     && c.Status == ConsultationStatus.Open
                     && c.Specialty == specialty));

    /// <summary>Names and chat thread ids needed to map a set of consultations, loaded in two queries.</summary>
    public sealed record Lookups(IReadOnlyDictionary<string, string> Names, IReadOnlyDictionary<int, int> ThreadIds);

    /// <summary>Loads the names of doctors (and of non-anonymous patients when <paramref name="withPatients"/>) and the session chat ids.</summary>
    public static async Task<Lookups> LoadLookupsAsync(
        IUnitOfWork uow, UserManager<ApplicationUser> users, IReadOnlyCollection<Consultation> rows, bool withPatients, CancellationToken ct)
    {
        var ids = rows.SelectMany(c => c.Answers.Select(a => a.DoctorId).Append(c.DoctorId ?? string.Empty));
        if (withPatients)
        {
            ids = ids.Concat(rows.Where(c => !c.IsAnonymous).Select(c => c.PatientId));
        }

        var names = await UserNames.LoadAsync(users, ids, ct);

        var sessionIds = rows.Where(c => c.Kind == ConsultationKind.Session).Select(c => (int?)c.Id).ToList();
        var threads = sessionIds.Count == 0
            ? new Dictionary<int, int>()
            : await uow.Repository<ChatThread>().Query()
                .Where(t => sessionIds.Contains(t.ConsultationId))
                .ToDictionaryAsync(t => t.ConsultationId!.Value, t => t.Id, ct);

        return new Lookups(names, threads);
    }

    public static ConsultationDto ToPatientDto(Consultation c, Lookups lookups) => new(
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
        c.ScheduledAt,
        c.DoctorId,
        c.DoctorId is null ? null : lookups.Names.GetValueOrDefault(c.DoctorId, string.Empty),
        c.ShareHealthProfile,
        c.Summary,
        lookups.ThreadIds.TryGetValue(c.Id, out var threadId) ? threadId : null,
        Attachments(c),
        Answers(c, lookups.Names));

    public static DoctorConsultationDto ToDoctorDto(Consultation c, Lookups lookups) => new(
        c.Id,
        c.Kind,
        c.Specialty,
        c.Title,
        c.Symptoms,
        c.IsAnonymous ? Anonymous : lookups.Names.GetValueOrDefault(c.PatientId, string.Empty),
        c.IsEmergency,
        c.Status,
        c.CreatedAt,
        c.ScheduledAt,
        c.ShareHealthProfile,
        c.Summary,
        lookups.ThreadIds.TryGetValue(c.Id, out var threadId) ? threadId : null,
        Attachments(c),
        Answers(c, lookups.Names));

    public static AttachmentDto ToDto(ConsultationAttachment a) =>
        new(a.Id, a.ContentType, $"/api/consultations/{a.ConsultationId}/attachments/{a.Id}", a.UploadedAt);

    public static AnswerDto ToDto(ConsultationAnswer a, IReadOnlyDictionary<string, string> names) =>
        new(a.Id, a.DoctorId, names.GetValueOrDefault(a.DoctorId, string.Empty), a.Content, a.CreatedAt);

    private static List<AttachmentDto> Attachments(Consultation c) => c.Attachments.OrderBy(a => a.Id).Select(ToDto).ToList();

    private static List<AnswerDto> Answers(Consultation c, IReadOnlyDictionary<string, string> names) =>
        c.Answers.OrderBy(a => a.Id).Select(a => ToDto(a, names)).ToList();
}
