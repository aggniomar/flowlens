namespace FlowLens.Infrastructure.Repositories;

/// <summary>Thrown when a host resolves to an address FlowLens must never call (private, local, cloud metadata…).</summary>
public sealed class BlockedAddressException : Exception
{
    public BlockedAddressException()
    {
    }

    public BlockedAddressException(string message)
        : base(message)
    {
    }

    public BlockedAddressException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
