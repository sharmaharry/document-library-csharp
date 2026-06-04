using DocumentLibrary.Core.Encryption;
using DocumentLibrary.Core.Models;
using DocumentLibrary.Core.Ooxml;
using Microsoft.Extensions.Logging;

namespace DocumentLibrary.Core.Documents;

public sealed class ExcelDocumentService : IExcelDocumentService
{
    private readonly ILogger<ExcelDocumentService> _logger;

    public ExcelDocumentService(ILogger<ExcelDocumentService> logger)
    {
        _logger = logger;
    }

    public Task<byte[]> CreateWorkbookAsync(ExcelDocumentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Task.Run(() =>
        {
            var xlsxBytes = XlsxBuilder.Build(request);

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                xlsxBytes = AesFileEncryption.Encrypt(xlsxBytes, request.Password);
                _logger.LogInformation("Excel workbook created and encrypted ({Bytes} bytes).", xlsxBytes.Length);
            }
            else
            {
                _logger.LogInformation("Excel workbook created ({Bytes} bytes).", xlsxBytes.Length);
            }

            return xlsxBytes;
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

            _logger.LogInformation("Password removed from Excel workbook ({Bytes} bytes).", decrypted.Length);
            return decrypted;
        }, ct);
    }
}
