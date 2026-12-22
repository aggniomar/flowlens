using System.Security.Cryptography;
using System.Xml.Linq;
using FlowLens.Infrastructure.Security;
using FluentAssertions;

namespace FlowLens.UnitTests.Security;

public sealed class KeyRingCipherTests
{
    private static readonly XElement _key = new("key", new XElement("value", "master-key-material"));

    [Fact]
    public void Decrypt_WithTheSameSecret_ReturnsTheKey()
    {
        var encrypted = new KeyRingCipher(new string('a', 40)).Encrypt(_key);

        encrypted.EncryptedElement.ToString().Should().NotContain("master-key-material");
        XNode.DeepEquals(new KeyRingCipher(new string('a', 40)).Decrypt(encrypted.EncryptedElement), _key).Should().BeTrue();
    }

    [Fact]
    public void Decrypt_WithAnotherSecret_Fails()
    {
        var encrypted = new KeyRingCipher(new string('a', 40)).Encrypt(_key);

        var act = () => new KeyRingCipher(new string('b', 40)).Decrypt(encrypted.EncryptedElement);

        act.Should().Throw<CryptographicException>();
    }
}
