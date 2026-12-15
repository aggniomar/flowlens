using FlowLens.Api.Common;
using FlowLens.Application.Credentials;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowLens.Api.Controllers;

/// <summary>The current user's saved provider tokens (EF-26). Token values are never returned (EF-21).</summary>
[Route("api/v1/credentials")]
[Authorize]
public sealed class CredentialsController(ICredentialService credentials) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CredentialResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await credentials.ListAsync(cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await credentials.DeleteAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ProblemFrom(result.Error!);
    }
}
