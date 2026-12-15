using FlowLens.Application.Providers;
using FlowLens.Domain.Repositories;

namespace FlowLens.Infrastructure.Providers;

public sealed class GitProviderFactory(IEnumerable<IGitProvider> providers) : IGitProviderFactory
{
    public IGitProvider? Find(GitProvider provider) => providers.FirstOrDefault(p => p.Type == provider);
}
