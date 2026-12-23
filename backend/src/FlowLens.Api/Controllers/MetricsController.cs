using FlowLens.Api.Common;
using FlowLens.Application.Metrics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowLens.Api.Controllers;

/// <summary>Activity KPIs (EF-38) and DORA metrics (EF-37) of a project for a period (EF-39): <c>?from=…&amp;to=…</c>, both optional.
/// <c>timeZone</c> (IANA name) sets the hours of the commit heatmap.</summary>
[Route("api/v1/projects/{projectId:guid}/metrics")]
[Authorize]
public sealed class MetricsController(IMetricsService metrics, IDoraMetricsService dora) : ApiControllerBase
{
    [HttpGet("activity")]
    [ProducesResponseType<ActivityMetricsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activity(Guid projectId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? timeZone, CancellationToken cancellationToken)
    {
        var result = await metrics.GetActivityAsync(projectId, Utc(from), Utc(to), timeZone, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }

    /// <summary>Weekly series for the charts: commits, lines, merged pull requests and pipelines.</summary>
    [HttpGet("timeseries")]
    [ProducesResponseType<TimeseriesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Timeseries(Guid projectId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
    {
        var result = await metrics.GetTimeseriesAsync(projectId, Utc(from), Utc(to), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }

    /// <summary>The five DORA metrics, each with its level and how reliable it is.</summary>
    [HttpGet("dora")]
    [ProducesResponseType<DoraMetricsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Dora(Guid projectId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
    {
        var result = await dora.GetAsync(projectId, Utc(from), Utc(to), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ProblemFrom(result.Error!);
    }

    private static DateTime? Utc(DateTime? value) => value?.ToUniversalTime();
}
