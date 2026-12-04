using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Constants;
using Shefaa.Services.Catalog;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Admin management of the medicine catalog and the banned list (BE2-16, FR-046, FR-012). Every change is audited.</summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/catalog")]
public class AdminCatalogController(ICatalogAdminService catalog) : ApiControllerBase
{
    /// <summary>Lists active ingredients (first 200 by name), each with whether it is banned and how many medicines contain it.</summary>
    /// <param name="query">Part of an ingredient name. Empty lists all.</param>
    /// <param name="banned">true for the banned list only, false for allowed ingredients only. Empty lists both.</param>
    /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("ingredients")]
    public async Task<ActionResult<IReadOnlyList<IngredientDto>>> Ingredients(
        [FromQuery] string? query, [FromQuery] bool? banned, CancellationToken ct) =>
        Ok(await catalog.ListIngredientsAsync(query, banned, ct));

    /// <summary>Adds an active ingredient. Returns 409 when the name exists.</summary>
    [HttpPost("ingredients")]
    public async Task<ActionResult<IngredientDto>> AddIngredient(
        [FromBody] AddIngredientRequest request,
        [FromServices] IValidator<AddIngredientRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);
        return Ok(await catalog.AddIngredientAsync(CurrentUserId, request.Name, ct));
    }

    /// <summary>
    /// Bans an ingredient. New listings of any medicine that contains it are refused, and open listings of such medicines
    /// are cancelled now. Returns how many were cancelled. 409 when it is already banned.
    /// </summary>
    [HttpPost("ingredients/{id:int}/ban")]
    public async Task<ActionResult<BanResultDto>> Ban(int id, CancellationToken ct) =>
        Ok(await catalog.BanAsync(CurrentUserId, id, ct));

    /// <summary>Lifts a ban. Listings cancelled by the ban stay cancelled. 404 when it is not banned.</summary>
    [HttpDelete("ingredients/{id:int}/ban")]
    public async Task<IActionResult> Unban(int id, CancellationToken ct)
    {
        await catalog.UnbanAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    /// <summary>Adds a medicine category. Returns 409 when the name exists.</summary>
    [HttpPost("categories")]
    public async Task<ActionResult<CategoryDto>> AddCategory(
        [FromBody] SaveCategoryRequest request,
        [FromServices] IValidator<SaveCategoryRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);
        return Ok(await catalog.AddCategoryAsync(CurrentUserId, request, ct));
    }

    /// <summary>Renames a category or changes whether it is prescription-only.</summary>
    [HttpPut("categories/{id:int}")]
    public async Task<ActionResult<CategoryDto>> UpdateCategory(
        int id,
        [FromBody] SaveCategoryRequest request,
        [FromServices] IValidator<SaveCategoryRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);
        return Ok(await catalog.UpdateCategoryAsync(CurrentUserId, id, request, ct));
    }

    /// <summary>Adds a medicine with its ingredients and strengths. Returns 409 when the brand name exists.</summary>
    [HttpPost("medicines")]
    public async Task<ActionResult<MedicineDto>> AddMedicine(
        [FromBody] SaveMedicineRequest request,
        [FromServices] IValidator<SaveMedicineRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);
        return Ok(await catalog.AddMedicineAsync(CurrentUserId, request, ct));
    }

    /// <summary>Edits a medicine: name, category, cold chain and the full ingredient list.</summary>
    [HttpPut("medicines/{id:int}")]
    public async Task<ActionResult<MedicineDto>> UpdateMedicine(
        int id,
        [FromBody] SaveMedicineRequest request,
        [FromServices] IValidator<SaveMedicineRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);
        return Ok(await catalog.UpdateMedicineAsync(CurrentUserId, id, request, ct));
    }
}
