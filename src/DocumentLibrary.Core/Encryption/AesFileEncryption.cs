using System.Security.Cryptography;
using System.Text;

namespace DocumentLibrary.Core.Encryption;

/// <summary>
/// AES-256-CBC file-level encryption with PBKDF2 key derivation.
/// Encrypted format: [4-byte magic "DLIB"][16-byte salt][16-byte IV][ciphertext]
/// </summary>
public static class AesFileEncryption
{
    private static readonly byte[] Magic = "DLIB"u8.ToArray();
    private const int SaltSize = 16;
    private const int KeyBytes = 32; // 256 bits
    private const int Iterations = 120_000;
    private static readonly HashAlgorithmName Digest = HashAlgorithmName.SHA256;

    public static byte[] Encrypt(byte[] plaintext, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = DeriveKey(password, salt);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        using var ms = new MemoryStream();
        ms.Write(Magic);
        ms.Write(salt);
        ms.Write(aes.IV);

        using var encryptor = aes.CreateEncryptor();
        using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write, leaveOpen: true))
            cs.Write(plaintext);

        return ms.ToArray();
    }

    public static byte[] Decrypt(byte[] cipherData, string password)
    {
        int headerLen = Magic.Length + SaltSize + 16; // magic + salt + IV
        if (cipherData.Length < headerLen)
            throw new ArgumentException("Data is too short to be a valid encrypted document.");

        // Verify magic header
        for (int i = 0; i < Magic.Length; i++)
        {
            if (cipherData[i] != Magic[i])
                throw new InvalidDataException(
                    "File does not appear to be a DocumentLibrary-encrypted document.");
        }

        var salt = cipherData[4..20];
        var iv = cipherData[20..36];
        var ciphertext = cipherData[36..];
        var key = DeriveKey(password, salt);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;

        using var ms = new MemoryStream();
        using var decryptor = aes.CreateDecryptor();
        using var cs = new CryptoStream(new MemoryStream(ciphertext), decryptor, CryptoStreamMode.Read);
        cs.CopyTo(ms);
        return ms.ToArray();
    }

    public static bool IsEncrypted(byte[] data)
    {
        if (data.Length < Magic.Length) return false;
        for (int i = 0; i < Magic.Length; i++)
            if (data[i] != Magic[i]) return false;
        return true;
    }

    private static byte[] DeriveKey(string password, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, Iterations, Digest, KeyBytes);
}
