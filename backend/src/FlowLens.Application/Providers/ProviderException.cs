namespace FlowLens.Application.Providers;

/// <summary>A provider API call that failed in a way the caller must handle (EF-36).</summary>
public sealed class ProviderException : Exception
{
    public ProviderException()
    {
    }

    public ProviderException(string message)
        : base(message)
    {
    }

    public ProviderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public ProviderException(ProviderErrorKind kind, string message, DateTimeOffset? retryAt = null, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
        RetryAt = retryAt;
    }

    public ProviderErrorKind Kind { get; } = ProviderErrorKind.Unavailable;

    public DateTimeOffset? RetryAt { get; }
}
