using FlowLens.Application.Common;

namespace FlowLens.Application.Metrics;

/// <summary>Les cinq métriques DORA (EF-37), calculées à partir des données collectées par la synchronisation.</summary>
public interface IDoraMetricsService
{
    /// <summary>since null = depuis le début ; until null = maintenant. 404 si le projet n'est pas à l'utilisateur.</summary>
    Task<Result<DoraMetricsResponse>> GetAsync(Guid projectId, DateTime? since, DateTime? until, CancellationToken cancellationToken = default);
}
