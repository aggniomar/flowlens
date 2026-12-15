namespace FlowLens.Api.Auth;

public static class RateLimitPolicies
{
    /// <summary>Fixed window per client IP on <c>/auth/*</c> (limit set by <c>RateLimiting:AuthPermitLimit</c>, per minute).</summary>
    public const string Auth = "auth";
}
