using System.Security.Cryptography;
using System.Text;
using DocumentLibrary.Core.Encryption;
using FluentAssertions;
using Xunit;

namespace DocumentLibrary.Tests;

public sealed class AesFileEncryptionTests
{
    [Fact]
    public void Encrypt_ThenDecrypt_ReturnsOriginalBytes()
    {
        var original = Encoding.UTF8.GetBytes("Hello, DocumentLibrary!");
        var encrypted = AesFileEncryption.Encrypt(original, "MyPass!1");
        var decrypted = AesFileEncryption.Decrypt(encrypted, "MyPass!1");
        decrypted.Should().Equal(original);
    }

    [Fact]
    public void Encrypt_ProducesDifferentOutputEachCall()
    {
        var data = Encoding.UTF8.GetBytes("same input");
        var enc1 = AesFileEncryption.Encrypt(data, "pass");
        var enc2 = AesFileEncryption.Encrypt(data, "pass");
        // Salt and IV are random so output must differ
        enc1.Should().NotEqual(enc2);
    }

    [Fact]
    public void Decrypt_WrongPassword_ThrowsCryptographicException()
    {
        var encrypted = AesFileEncryption.Encrypt(Encoding.UTF8.GetBytes("secret"), "correct");
        var act = () => AesFileEncryption.Decrypt(encrypted, "wrong");
        act.Should().Throw<CryptographicException>();
    }

    [Fact]
    public void Decrypt_InvalidMagicHeader_ThrowsInvalidDataException()
    {
        var garbage = new byte[64];
        RandomNumberGenerator.Fill(garbage);
        var act = () => AesFileEncryption.Decrypt(garbage, "pass");
        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void IsEncrypted_ReturnsTrueForEncryptedData()
    {
        var encrypted = AesFileEncryption.Encrypt(new byte[] { 1, 2, 3 }, "p");
        AesFileEncryption.IsEncrypted(encrypted).Should().BeTrue();
    }

    [Fact]
    public void IsEncrypted_ReturnsFalseForPlainData()
    {
        var plain = Encoding.UTF8.GetBytes("PK\x03\x04some docx bytes here");
        AesFileEncryption.IsEncrypted(plain).Should().BeFalse();
    }
}
