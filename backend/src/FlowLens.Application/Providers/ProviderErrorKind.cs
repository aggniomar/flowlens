namespace FlowLens.Application.Providers;

public enum ProviderErrorKind
{
    /// <summary>401: the token is missing, revoked or expired.</summary>
    Unauthorized,

    /// <summary>The quota of API calls is used up; retry after <see cref="ProviderException.RetryAt"/>.</summary>
    RateLimited,

    /// <summary>Network error, timeout or 5xx.</summary>
    Unavailable,
}
