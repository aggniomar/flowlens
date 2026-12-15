namespace FlowLens.Infrastructure.Options;

/// <summary>Settings of the repository link probe (section "Detection").</summary>
public sealed class DetectionOptions
{
    public const string SectionName = "Detection";

    /// <summary>Maximum time of one call to a provider API (anti-SSRF: no slow internal service can hold a request).</summary>
    public int ProbeTimeoutSeconds { get; set; } = 5;
}
