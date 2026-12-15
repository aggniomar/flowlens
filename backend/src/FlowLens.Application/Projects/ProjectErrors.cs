using FlowLens.Application.Common;

namespace FlowLens.Application.Projects;

/// <summary>Errors returned by the project use cases (titles are shown to the user, in French).</summary>
public static class ProjectErrors
{
    /// <summary>Also returned for another user's project, so its existence is not revealed (EF-17).</summary>
    public static readonly AppError NotFound =
        new("project-not-found", "Projet introuvable.", ErrorKind.NotFound);

    public static readonly AppError NameTaken =
        new("project-name-taken", "Vous avez déjà un projet avec ce nom.", ErrorKind.Conflict);
}
