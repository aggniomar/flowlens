using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using FlowLens.Infrastructure.Options;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FlowLens.Infrastructure.Security;

/// <summary>
/// Encrypts the Data Protection keys (AES-256-GCM) before they reach the database, with a key derived from
/// <c>DataProtection:Secret</c>. The secret stays in the server's settings: a stolen database alone reveals no token.
/// Losing or changing the secret makes the saved provider tokens unreadable: users must enter them again.
/// </summary>
public sealed class KeyRingCipher : IXmlEncryptor, IXmlDecryptor
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly byte[] _key;

    /// <summary>Data Protection creates the decryptor itself, with this constructor.</summary>
    public KeyRingCipher(IServiceProvider services)
        : this(services.GetRequiredService<IOptions<KeyRingOptions>>().Value.Secret)
    {
    }

    public KeyRingCipher(string secret) =>
        _key = HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(secret), 32, info: "FlowLens.KeyRing.v1"u8.ToArray());

    public EncryptedXmlInfo Encrypt(XElement plaintextElement)
    {
        var plain = Encoding.UTF8.GetBytes(plaintextElement.ToString(SaveOptions.DisableFormatting));
        var output = new byte[NonceSize + TagSize + plain.Length];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plain, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize));
        return new EncryptedXmlInfo(new XElement("encryptedKey", Convert.ToBase64String(output)), typeof(KeyRingCipher));
    }

    public XElement Decrypt(XElement encryptedElement)
    {
        var input = Convert.FromBase64String(encryptedElement.Value);
        var plain = new byte[input.Length - NonceSize - TagSize];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(input.AsSpan(0, NonceSize), input.AsSpan(NonceSize + TagSize), input.AsSpan(NonceSize, TagSize), plain);
        return XElement.Parse(Encoding.UTF8.GetString(plain));
    }
}
