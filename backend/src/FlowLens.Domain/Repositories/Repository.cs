using FlowLens.Domain.Projects;

namespace FlowLens.Domain.Repositories;

/// <summary>The Git repository linked to a project (one per project for the MVP).</summary>
public class Repository
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProjectId { get; set; }

    public Project Project { get; set; } = null!;

    /// <summary>Null for a public repository read without the user's token.</summary>
    public Guid? CredentialId { get; set; }

    public GitProvider Provider { get; set; }

    public string Host { get; set; } = string.Empty;

    public bool IsSelfHosted { get; set; }

    /// <summary>The provider's own id of the repository (stable across renames).</summary>
    public string ExternalId { get; set; } = string.Empty;

    /// <summary><c>owner/name</c> (GitHub, Bitbucket) or <c>group/sub/name</c> (GitLab).</summary>
    public string FullPath { get; set; } = string.Empty;

    public string WebUrl { get; set; } = string.Empty;

    public string? DefaultBranch { get; set; }

    public bool IsPrivate { get; set; }

    public SyncMode SyncMode { get; set; } = SyncMode.Scheduled;

    public string? WebhookId { get; set; }

    public string? WebhookSecretEncrypted { get; set; }

    public DateTime? LastSyncedAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
