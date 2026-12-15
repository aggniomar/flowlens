namespace FlowLens.Domain.Repositories;

/// <summary>Git hosting family. Cloud and self-hosted instances of the same family share one API (EF-19).</summary>
public enum GitProvider
{
    GitHub,
    GitLab,
    Bitbucket,
}
