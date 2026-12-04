using FluentValidation;
using Shefaa.Core.Enums;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for a new donation listing (BE2-02).</summary>
public class CreateListingRequestValidator : AbstractValidator<CreateListingRequest>
{
    public CreateListingRequestValidator()
    {
        RuleFor(x => x.ListingType).IsInEnum();

        When(x => x.ListingType == ListingType.Medicine, () =>
        {
            RuleFor(x => x.MedicineId).NotNull().GreaterThan(0)
                .WithMessage("A medicine listing needs a medicine.");
            RuleFor(x => x.EquipmentTypeId).Null()
                .WithMessage("A medicine listing cannot have an equipment type.");
            RuleFor(x => x.ExpiryDate).NotNull()
                .WithMessage("A medicine listing needs an expiry date.");
        });

        When(x => x.ListingType == ListingType.Equipment, () =>
        {
            RuleFor(x => x.EquipmentTypeId).NotNull().GreaterThan(0)
                .WithMessage("An equipment listing needs an equipment type.");
            RuleFor(x => x.MedicineId).Null()
                .WithMessage("An equipment listing cannot have a medicine.");
        });

        RuleFor(x => x.Quantity).InclusiveBetween(1, 1000);
        RuleFor(x => x.Condition).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(500);
        RuleFor(x => x.LocationLat).InclusiveBetween(-90, 90);
        RuleFor(x => x.LocationLng).InclusiveBetween(-180, 180);
        RuleFor(x => x.District).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Governorate).NotEmpty().MaximumLength(100);
        RuleFor(x => x.HandoverMethod).IsInEnum();

        RuleFor(x => x.PartnerId).NotNull().GreaterThan(0)
            .When(x => x.HandoverMethod == HandoverMethod.PartnerPharmacy)
            .WithMessage("Partner pharmacy handover needs a partner.");
    }
}

/// <summary>Input rules for editing a listing (BE2-02).</summary>
public class UpdateListingRequestValidator : AbstractValidator<UpdateListingRequest>
{
    public UpdateListingRequestValidator()
    {
        RuleFor(x => x.Quantity).InclusiveBetween(1, 1000);
        RuleFor(x => x.Condition).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(500);
        RuleFor(x => x.LocationLat).InclusiveBetween(-90, 90);
        RuleFor(x => x.LocationLng).InclusiveBetween(-180, 180);
        RuleFor(x => x.District).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Governorate).NotEmpty().MaximumLength(100);
        RuleFor(x => x.HandoverMethod).IsInEnum();

        RuleFor(x => x.PartnerId).NotNull().GreaterThan(0)
            .When(x => x.HandoverMethod == HandoverMethod.PartnerPharmacy)
            .WithMessage("Partner pharmacy handover needs a partner.");
    }
}