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

    /// <summary>The request is well formed but cannot be processed (HTTP 422).</summary>
    Unprocessable,

    /// <summary>An external service (Git provider) did not answer usefully (HTTP 503).</summary>
    Unavailable,
}
