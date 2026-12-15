using FlowLens.Api.Common;
using FlowLens.Application.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowLens.Api.Controllers;

/// <summary>The repository linked to a project (EF-18 to EF-27): detect a pasted link, then add it.</summary>
[Route("api/v1/projects/{projectId:guid}/repository")]
[Authorize]
public sealed class ProjectRepositoryController(IProjectRepositoryService repositories) : ApiControllerBase
{
    /// <summary>Recognises the provider of a pasted link and tells whether a token is needed. Saves nothing.</summary>
    [HttpPost("detect")]
    [ProducesResponseType<RepositoryDetectionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Detect(Guid projectId, DetectRepositoryRequest request, CancellationToken cancellationToken)
    {
        var result = await repositories.DetectAsync(projectId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }

    /// <summary>
    /// Adds the repository: checks access (with the token if one is given), saves the token encrypted, refuses a
    /// repository already in one of the user's projects (409), and queues the first analysis (202 + job id).
    /// </summary>
    [HttpPost]
    [ProducesResponseType<AddRepositoryResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Add(Guid projectId, AddRepositoryRequest request, CancellationToken cancellationToken)
    {
        var result = await repositories.AddAsync(projectId, request, cancellationToken);
        return result.IsSuccess ? Accepted(result.Value) : ProblemFrom(result.Error!);
    }
}
