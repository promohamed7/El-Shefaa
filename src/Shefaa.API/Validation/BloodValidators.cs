using FluentValidation;
using Shefaa.Core.Constants;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for a blood donor registration (BE3-06).</summary>
public class RegisterDonorRequestValidator : AbstractValidator<RegisterDonorRequest>
{
    public RegisterDonorRequestValidator()
    {
        RuleFor(x => x.BloodType).Must(BloodGroups.IsValid)
            .WithMessage("Blood type must be one of A+, A-, B+, B-, AB+, AB-, O+, O-.");
        RuleFor(x => x.Governorate).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Lat).InclusiveBetween(-90, 90);
        RuleFor(x => x.Lng).InclusiveBetween(-180, 180);
    }
}

/// <summary>Input rules for a blood request (BE3-06).</summary>
public class CreateBloodRequestValidator : AbstractValidator<CreateBloodRequest>
{
    public CreateBloodRequestValidator()
    {
        RuleFor(x => x.BloodType).Must(BloodGroups.IsValid)
            .WithMessage("Blood type must be one of A+, A-, B+, B-, AB+, AB-, O+, O-.");
        RuleFor(x => x.Units).InclusiveBetween(1, 20);
        RuleFor(x => x.HospitalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Governorate).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Lat).InclusiveBetween(-90, 90);
        RuleFor(x => x.Lng).InclusiveBetween(-180, 180);
        RuleFor(x => x.RadiusKm).InclusiveBetween(1, 200).When(x => x.RadiusKm is not null);
        RuleFor(x => x.Urgency).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
