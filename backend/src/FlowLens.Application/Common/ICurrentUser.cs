namespace FlowLens.Application.Common;

/// <summary>The authenticated user of the current request (null outside a request, e.g. in background jobs).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
