using FluentValidation;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for a "Medicine Needed" request (BE2-13).</summary>
public class CreateNeedRequestValidator : AbstractValidator<CreateNeedRequest>
{
    public CreateNeedRequestValidator()
    {
        RuleFor(x => x.MedicineId).GreaterThan(0);
        RuleFor(x => x.Urgency).IsInEnum();
        RuleFor(x => x.Governorate).NotEmpty().MaximumLength(100);

        RuleFor(x => x).Must(x => (x.Lat is null) == (x.Lng is null))
            .WithMessage("Send both lat and lng, or neither.");
        RuleFor(x => x.Lat).InclusiveBetween(-90, 90).When(x => x.Lat is not null);
        RuleFor(x => x.Lng).InclusiveBetween(-180, 180).When(x => x.Lng is not null);

        RuleFor(x => x.RadiusKm).InclusiveBetween(1, 500).When(x => x.RadiusKm is not null);
        RuleFor(x => x.RadiusKm).Null().When(x => x.Lat is null)
            .WithMessage("A radius needs lat and lng.");
    }
}