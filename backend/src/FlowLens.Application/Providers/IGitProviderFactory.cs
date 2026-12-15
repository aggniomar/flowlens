using FlowLens.Domain.Repositories;

namespace FlowLens.Application.Providers;

public interface IGitProviderFactory
{
    /// <summary>The adapter of a provider family, or null if it is not supported yet (Bitbucket: Phase 3).</summary>
    IGitProvider? Find(GitProvider provider);
}
