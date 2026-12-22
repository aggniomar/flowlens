namespace FlowLens.Infrastructure.Security;

/// <summary>One Data Protection key, encrypted by <see cref="KeyRingCipher"/>. Used where the disk does not survive a restart.</summary>
public class StoredDataProtectionKey
{
    public int Id { get; set; }

    public string? FriendlyName { get; set; }

    public string Xml { get; set; } = string.Empty;
}
