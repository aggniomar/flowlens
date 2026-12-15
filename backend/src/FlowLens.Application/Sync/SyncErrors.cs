using FlowLens.Application.Common;

namespace FlowLens.Application.Sync;

public static class SyncErrors
{
    public static readonly AppError NotFound =
        new("sync-job-not-found", "Synchronisation introuvable.", ErrorKind.NotFound);

    public static readonly AppError NoRepository =
        new("project-without-repository", "Ajoutez d'abord un dépôt à ce projet.", ErrorKind.Unprocessable);
}
