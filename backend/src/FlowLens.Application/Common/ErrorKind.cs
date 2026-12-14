namespace FlowLens.Application.Common;

/// <summary>Category of a business error; the API maps it to an HTTP status code.</summary>
public enum ErrorKind
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Locked,
}
