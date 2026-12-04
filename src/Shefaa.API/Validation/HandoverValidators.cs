using FluentValidation;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for the handover code (BE2-12).</summary>
public class ConfirmHandoverInputValidator : AbstractValidator<ConfirmHandoverInput>
{
    public ConfirmHandoverInputValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Matches(@"^\d{4}$").WithMessage("The code is 4 digits.");
    }
}