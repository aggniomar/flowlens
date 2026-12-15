using FlowLens.Api.Common;
using FlowLens.Application.Sync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowLens.Api.Controllers;

/// <summary>Synchronisations of a project's repository (EF-32, EF-35).</summary>
[Route("api/v1")]
[Authorize]
public sealed class SyncController(ISyncService sync) : ApiControllerBase
{
    /// <summary>"Resynchroniser": queues a synchronisation, or returns the one already waiting or running.</summary>
    [HttpPost("projects/{projectId:guid}/sync")]
    [ProducesResponseType<SyncJobResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Start(Guid projectId, CancellationToken cancellationToken)
    {
        var result = await sync.StartAsync(projectId, cancellationToken);
        return result.IsSuccess ? Accepted(result.Value) : ProblemFrom(result.Error!);
    }

    /// <summary>The project's last 20 synchronisations, newest first.</summary>
    [HttpGet("projects/{projectId:guid}/sync-jobs")]
    [ProducesResponseType<IReadOnlyList<SyncJobResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(Guid projectId, CancellationToken cancellationToken)
    {
        var result = await sync.ListAsync(projectId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }

    /// <summary>One synchronisation with its progress per resource (polled every 2 s by the "Analyse en cours" screen).</summary>
    [HttpGet("sync-jobs/{id:guid}")]
    [ProducesResponseType<SyncJobResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await sync.GetAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }
}
