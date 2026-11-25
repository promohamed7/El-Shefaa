using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Entities;
using Shefaa.Services.Contracts;
using Shefaa.Services.Profiles;

namespace Shefaa.API.Controllers;

/// <summary>People the signed-in user cares for (FR-008). Dependents are a Could item in BE1.</summary>
[ApiController]
[Authorize]
[Route("api/dependents")]
public class DependentsController(IProfileService profiles) : ApiControllerBase
{
    /// <summary>Lists the caller's dependents.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Dependent>>> List(CancellationToken ct) =>
        Ok(await profiles.ListDependentsAsync(CurrentUserId, ct));

    /// <summary>Adds a dependent.</summary>
    [HttpPost]
    public async Task<ActionResult<Dependent>> Add(
        [FromBody] DependentRequest request,
        [FromServices] IValidator<DependentRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Created($"api/dependents", await profiles.AddDependentAsync(CurrentUserId, request, ct));
    }

    /// <summary>Renames a dependent the caller owns.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] DependentRequest request,
        [FromServices] IValidator<DependentRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        await profiles.UpdateDependentAsync(CurrentUserId, id, request, ct);
        return NoContent();
    }

    /// <summary>Removes a dependent the caller owns.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await profiles.DeleteDependentAsync(CurrentUserId, id, ct);
        return NoContent();
    }
}
