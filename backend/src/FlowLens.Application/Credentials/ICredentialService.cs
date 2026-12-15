using FlowLens.Application.Common;

namespace FlowLens.Application.Credentials;

/// <summary>The current user's saved provider tokens (EF-26).</summary>
public interface ICredentialService
{
    Task<IReadOnlyList<CredentialResponse>> ListAsync(CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
