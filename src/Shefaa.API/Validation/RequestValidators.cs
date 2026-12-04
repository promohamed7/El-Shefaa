using FluentValidation;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for a donation request (BE2-08).</summary>
public class CreateRequestInputValidator : AbstractValidator<CreateRequestInput>
{
    public CreateRequestInputValidator()
    {
        RuleFor(x => x.Quantity).InclusiveBetween(1, 1000);
        RuleFor(x => x.Message).MaximumLength(1000);
        RuleFor(x => x.DependentId).GreaterThan(0).When(x => x.DependentId is not null);
    }
}