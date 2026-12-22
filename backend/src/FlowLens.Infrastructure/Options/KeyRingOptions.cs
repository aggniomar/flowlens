namespace FlowLens.Infrastructure.Options;

/// <summary>Where the Data Protection keys live (section <c>DataProtection</c>).</summary>
public sealed class KeyRingOptions
{
    public const string SectionName = "DataProtection";

    /// <summary>A folder that survives restarts. Used when there is no <see cref="Secret"/>.</summary>
    public string? KeysPath { get; set; }

    /// <summary>At least 32 characters. When set, the keys are kept in the database, encrypted with it.</summary>
    public string Secret { get; set; } = string.Empty;
}
