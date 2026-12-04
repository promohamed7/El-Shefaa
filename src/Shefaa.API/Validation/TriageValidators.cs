using FluentValidation;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for a triage step (BE3-09). Limits keep model prompts small.</summary>
public class TriageRequestValidator : AbstractValidator<TriageRequest>
{
    public TriageRequestValidator()
    {
        RuleFor(x => x.Symptoms).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Age).InclusiveBetween(0, 120).When(x => x.Age is not null);
        RuleFor(x => x.Answers).Must(a => a is null || a.Count <= 10).WithMessage("At most 10 answers.");
        RuleForEach(x => x.Answers).ChildRules(turn =>
        {
            turn.RuleFor(t => t.Question).NotEmpty().MaximumLength(500);
            turn.RuleFor(t => t.Answer).NotEmpty().MaximumLength(1000);
        });
    }
}
