using DocumentLibrary.Core.Models;

namespace DocumentLibrary.Core.Documents;

public interface IWordDocumentService
{
    /// <summary>Builds a .docx file from the request. If Password is set, the bytes are AES-256 encrypted.</summary>
    Task<byte[]> CreateDocumentAsync(WordDocumentRequest request, CancellationToken ct = default);

    /// <summary>
    /// Decrypts a DocumentLibrary-encrypted .docx file, returning the raw OOXML bytes.
    /// Throws <see cref="InvalidDataException"/> when the magic header is missing.
    /// Throws <see cref="System.Security.Cryptography.CryptographicException"/> on wrong password.
    /// </summary>
    Task<byte[]> RemovePasswordAsync(Stream encryptedDocument, string password, CancellationToken ct = default);
}
