using FlowLens.Api.Auth;
using FlowLens.Api.Common;
using FlowLens.Application.Auth;
using FlowLens.Application.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowLens.Api.Controllers;

/// <summary>The current user's profile (EF-11) and account deletion (EF-12).</summary>
[Route("api/v1/me")]
[Authorize]
public sealed class MeController(IProfileService profiles) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await profiles.GetAsync(CurrentUserId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }

    [HttpPut]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await profiles.UpdateAsync(CurrentUserId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        var result = await profiles.DeleteAsync(CurrentUserId, cancellationToken);
        if (!result.IsSuccess)
        {
            return ProblemFrom(result.Error!);
        }

        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }
}
