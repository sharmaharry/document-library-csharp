using DocumentLibrary.Core.Encryption;
using DocumentLibrary.Core.Models;
using DocumentLibrary.Core.Ooxml;
using Microsoft.Extensions.Logging;

namespace DocumentLibrary.Core.Documents;

public sealed class WordDocumentService : IWordDocumentService
{
    private readonly ILogger<WordDocumentService> _logger;

    public WordDocumentService(ILogger<WordDocumentService> logger)
    {
        _logger = logger;
    }

    public Task<byte[]> CreateDocumentAsync(WordDocumentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Task.Run(() =>
        {
            var docxBytes = DocxBuilder.Build(request);

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                docxBytes = AesFileEncryption.Encrypt(docxBytes, request.Password);
                _logger.LogInformation("Word document created and encrypted ({Bytes} bytes).", docxBytes.Length);
            }
            else
            {
                _logger.LogInformation("Word document created ({Bytes} bytes).", docxBytes.Length);
            }

            return docxBytes;
        }, ct);
    }

    public Task<byte[]> RemovePasswordAsync(Stream encryptedDocument, string password, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(encryptedDocument);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        return Task.Run(() =>
        {
            using var ms = new MemoryStream();
            encryptedDocument.CopyTo(ms);
            var raw = ms.ToArray();

            var decrypted = AesFileEncryption.Decrypt(raw, password);

            _logger.LogInformation("Password removed from Word document ({Bytes} bytes).", decrypted.Length);
            return decrypted;
        }, ct);
    }
}
