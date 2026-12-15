using FlowLens.Application.Common;

namespace FlowLens.Application.Credentials;

public static class CredentialErrors
{
    public static readonly AppError NotFound =
        new("credential-not-found", "Jeton introuvable.", ErrorKind.NotFound);
}
