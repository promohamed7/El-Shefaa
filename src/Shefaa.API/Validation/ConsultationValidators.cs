using FluentValidation;
using Shefaa.Core.Constants;
using Shefaa.Services.Consultations;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for a new medical question (BE3-01).</summary>
public class CreateConsultationRequestValidator : AbstractValidator<CreateConsultationRequest>
{
    public CreateConsultationRequestValidator()
    {
        RuleFor(x => x.Specialty).NotEmpty()
            .Must(s => Specialties.Normalize(s) is not null)
            .WithMessage("Unknown specialty. Use one of GET /api/consultations/specialties.");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Symptoms).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.DependentId).GreaterThan(0).When(x => x.DependentId is not null);
        RuleFor(x => x.AcceptDisclaimer).Equal(true)
            .WithMessage("You must accept the medical disclaimer before asking a question.");
    }
}

/// <summary>Input rules for a new availability slot (BE3-04).</summary>
public class CreateSlotRequestValidator : AbstractValidator<CreateSlotRequest>
{
    public CreateSlotRequestValidator()
    {
        RuleFor(x => x.StartsAt).NotEmpty();
        RuleFor(x => x.DurationMinutes).InclusiveBetween(SessionService.MinMinutes, SessionService.MaxMinutes);
    }
}

/// <summary>Input rules for booking a session (BE3-04).</summary>
public class BookSessionRequestValidator : AbstractValidator<BookSessionRequest>
{
    public BookSessionRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Symptoms).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.DependentId).GreaterThan(0).When(x => x.DependentId is not null);
        RuleFor(x => x.AcceptDisclaimer).Equal(true)
            .WithMessage("You must accept the medical disclaimer before booking.");
    }
}
