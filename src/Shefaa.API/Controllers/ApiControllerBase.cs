using System.Security.Claims;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;

namespace Shefaa.API.Controllers;

/// <summary>Shared helpers for API controllers.</summary>
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Id of the signed-in user, read from the token. Throws 401 when missing.</summary>
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();

    /// <summary>Converts FluentValidation errors into a 400 ValidationProblem.</summary>
    protected ActionResult ValidationFailed(ValidationResult result) =>
        ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));
}
