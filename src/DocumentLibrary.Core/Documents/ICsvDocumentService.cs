using DocumentLibrary.Core.Models;

namespace DocumentLibrary.Core.Documents;

public interface ICsvDocumentService
{
    /// <summary>Builds a CSV file from the request. If Password is set, the bytes are AES-256 encrypted.</summary>
    Task<byte[]> CreateCsvAsync(CsvDocumentRequest request, CancellationToken ct = default);

    /// <summary>
    /// Decrypts a DocumentLibrary-encrypted CSV file, returning the raw UTF-8 CSV bytes.
    /// Throws <see cref="InvalidDataException"/> when the magic header is missing.
    /// Throws <see cref="System.Security.Cryptography.CryptographicException"/> on wrong password.
    /// </summary>
    Task<byte[]> RemovePasswordAsync(Stream encryptedDocument, string password, CancellationToken ct = default);
}
