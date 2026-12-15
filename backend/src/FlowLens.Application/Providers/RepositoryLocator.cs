using FlowLens.Domain.Repositories;

namespace FlowLens.Application.Providers;

/// <summary>Where a repository lives: provider family, host and path (<c>owner/name</c> or <c>group/sub/name</c>).</summary>
public sealed record RepositoryLocator(GitProvider Provider, string Host, bool IsSelfHosted, string Path);
