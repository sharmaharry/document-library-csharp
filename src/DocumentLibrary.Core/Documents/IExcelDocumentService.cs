using DocumentLibrary.Core.Models;

namespace DocumentLibrary.Core.Documents;

public interface IExcelDocumentService
{
    /// <summary>Builds a .xlsx file from the request. If Password is set, the bytes are AES-256 encrypted.</summary>
    Task<byte[]> CreateWorkbookAsync(ExcelDocumentRequest request, CancellationToken ct = default);

    /// <summary>
    /// Decrypts a DocumentLibrary-encrypted .xlsx file, returning the raw OOXML bytes.
    /// Throws <see cref="InvalidDataException"/> when the magic header is missing.
    /// Throws <see cref="System.Security.Cryptography.CryptographicException"/> on wrong password.
    /// </summary>
    Task<byte[]> RemovePasswordAsync(Stream encryptedDocument, string password, CancellationToken ct = default);
}
