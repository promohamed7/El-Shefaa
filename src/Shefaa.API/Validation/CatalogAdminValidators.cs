using FluentValidation;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Validation;

/// <summary>Input rules for catalog administration (BE2-16).</summary>
public class AddIngredientRequestValidator : AbstractValidator<AddIngredientRequest>
{
    public AddIngredientRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    public SaveCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public class SaveMedicineRequestValidator : AbstractValidator<SaveMedicineRequest>
{
    public SaveMedicineRequestValidator()
    {
        RuleFor(x => x.BrandName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CategoryId).GreaterThan(0);
        // A medicine has at least one ingredient (D-08), each listed once.
        RuleFor(x => x.Ingredients).NotEmpty().WithMessage("Add at least one active ingredient.");
        RuleFor(x => x.Ingredients)
            .Must(list => list.Select(i => i.ActiveIngredientId).Distinct().Count() == list.Count)
            .When(x => x.Ingredients is { Count: > 0 })
            .WithMessage("Each ingredient can be listed once.");
        RuleForEach(x => x.Ingredients).ChildRules(i =>
        {
            i.RuleFor(x => x.ActiveIngredientId).GreaterThan(0);
            i.RuleFor(x => x.Strength).NotEmpty().MaximumLength(50);
        });
    }
}
