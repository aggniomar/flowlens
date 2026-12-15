using FlowLens.Application.Common;

namespace FlowLens.Application.Repositories;

/// <summary>Normalises a link, identifies the provider (known hosts, then probing) and tests the visibility (EF-18 to EF-20).</summary>
public interface IRepositoryLinkDetector
{
    Task<Result<RepositoryDetectionResponse>> DetectAsync(string rawUrl, CancellationToken cancellationToken = default);
}
