using Microsoft.EntityFrameworkCore;
using Shefaa.Core.Entities;
using Shefaa.Core.Interfaces;
using Shefaa.Services.Common;

namespace Shefaa.Services.Consultations;

/// <summary>Cleaned text of a question or session request, with the emergency signs found in it.</summary>
public record ConsultationDetails(string Title, string Symptoms, IReadOnlyList<string> WarningSigns);

/// <summary>Rules shared by questions (BE3-01) and booked sessions (BE3-04), so both check the same things.</summary>
public static class ConsultationRules
{
    /// <summary>
    /// Checks the disclaimer, that title and symptoms are not empty after removing HTML, and that the dependent
    /// belongs to the patient (404 otherwise). Returns the cleaned text and the emergency signs.
    /// </summary>
    public static async Task<ConsultationDetails> ValidateRequestAsync(
        IUnitOfWork uow, string patientId, bool acceptDisclaimer, string title, string symptoms, int? dependentId, CancellationToken ct)
    {
        if (!acceptDisclaimer)
        {
            throw new BusinessRuleException("You must accept the medical disclaimer before asking a question.");
        }

        var cleanTitle = InputSanitizer.Clean(title) ?? string.Empty;
        var cleanSymptoms = InputSanitizer.Clean(symptoms) ?? string.Empty;
        if (cleanTitle.Length == 0 || cleanSymptoms.Length == 0)
        {
            throw new BusinessRuleException("Title and symptoms are required.");
        }

        if (dependentId is not null)
        {
            var ownsDependent = await uow.Repository<Dependent>().Query()
                .AnyAsync(d => d.Id == dependentId && d.UserId == patientId, ct);
            if (!ownsDependent)
            {
                throw new NotFoundException("Dependent not found.");
            }
        }

        return new ConsultationDetails(cleanTitle, cleanSymptoms, EmergencyDetector.Find($"{cleanTitle}\n{cleanSymptoms}"));
    }
}

/// <summary>Who counts as a doctor for consultations: a user with a verified doctor profile (BE1-09).</summary>
public static class DoctorAccess
{
    /// <summary>Returns the verified doctor profile, or throws 403.</summary>
    public static async Task<DoctorProfile> RequireVerifiedAsync(IUnitOfWork uow, string userId, CancellationToken ct)
    {
        var doctor = await uow.Repository<DoctorProfile>().Query().FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (doctor is null || !doctor.IsVerified)
        {
            throw new ForbiddenException("Only verified doctors can do this. Submit your documents for verification first.");
        }

        return doctor;
    }
}
