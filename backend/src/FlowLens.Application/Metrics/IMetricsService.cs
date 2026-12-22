using FlowLens.Application.Common;

namespace FlowLens.Application.Metrics;

/// <summary>KPI d'activité calculés à partir des données collectées par la synchronisation.</summary>
public interface IMetricsService
{
    /// <summary>since null = depuis le début ; until null = maintenant (paramètres « from » et « to » de l'API). timeZone (IANA, ex. « Africa/Casablanca ») : fuseau de la carte jour × heure, UTC si absent ou inconnu. 404 si le projet n'est pas à l'utilisateur.</summary>
    Task<Result<ActivityMetricsResponse>> GetActivityAsync(Guid projectId, DateTime? since, DateTime? until, string? timeZone = null, CancellationToken cancellationToken = default);

    Task<Result<TimeseriesResponse>> GetTimeseriesAsync(Guid projectId, DateTime? since, DateTime? until, CancellationToken cancellationToken = default);
}
