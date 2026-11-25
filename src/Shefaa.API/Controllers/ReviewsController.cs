using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Core.Entities;
using Shefaa.Services.Contracts;
using Shefaa.Services.Moderation;

namespace Shefaa.API.Controllers;

/// <summary>Ratings of other users (BE1-13).</summary>
[ApiController]
[Authorize]
[Route("api/reviews")]
public class ReviewsController(IReviewService reviews) : ApiControllerBase
{
    /// <summary>Rates another user from 1 to 5. Updates the reviewee's trust score.</summary>
    [HttpPost]
    public async Task<ActionResult<Review>> Create(
        [FromBody] ReviewRequest request,
        [FromServices] IValidator<ReviewRequest> validator,
        CancellationToken ct)
    {
        var check = await validator.ValidateAsync(request, ct);
        if (!check.IsValid) return ValidationFailed(check);

        return Created("api/reviews", await reviews.AddAsync(CurrentUserId, request, ct));
    }
}
