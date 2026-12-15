namespace FlowLens.Domain.Projects;

/// <summary>Lifecycle of a project (VIDE / EN_ANALYSE / PRÊT / ERREUR / ACCÈS_PERDU in the specification).</summary>
public enum ProjectStatus
{
    /// <summary>No repository linked yet.</summary>
    Empty,

    /// <summary>First synchronisation in progress.</summary>
    Analyzing,

    /// <summary>Data collected, metrics available.</summary>
    Ready,

    /// <summary>The last synchronisation failed.</summary>
    Failed,

    /// <summary>The access token was revoked or the repository is no longer reachable.</summary>
    AccessLost,
}
