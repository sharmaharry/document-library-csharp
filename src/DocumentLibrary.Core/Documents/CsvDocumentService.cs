using System.Text;
using DocumentLibrary.Core.Encryption;
using DocumentLibrary.Core.Models;
using Microsoft.Extensions.Logging;

namespace DocumentLibrary.Core.Documents;

public sealed class CsvDocumentService : ICsvDocumentService
{
    private readonly ILogger<CsvDocumentService> _logger;

    public CsvDocumentService(ILogger<CsvDocumentService> logger)
    {
        _logger = logger;
    }

    public Task<byte[]> CreateCsvAsync(CsvDocumentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Task.Run(() =>
        {
            var csvBytes = BuildCsv(request);

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                csvBytes = AesFileEncryption.Encrypt(csvBytes, request.Password);
                _logger.LogInformation("CSV created and encrypted ({Bytes} bytes).", csvBytes.Length);
            }
            else
            {
                _logger.LogInformation("CSV created ({Bytes} bytes).", csvBytes.Length);
            }

            return csvBytes;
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

            _logger.LogInformation("Password removed from CSV ({Bytes} bytes).", decrypted.Length);
            return decrypted;
        }, ct);
    }

    private static byte[] BuildCsv(CsvDocumentRequest request)
    {
        var sb = new StringBuilder();

        if (request.Headers.Count > 0)
        {
            sb.AppendLine(BuildRow(request.Headers, request.Delimiter));
        }

        foreach (var row in request.Rows)
        {
            sb.AppendLine(BuildRow(row, request.Delimiter));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    /// <summary>
    /// Serializes a single CSV row. Fields containing the delimiter, double-quotes,
    /// or newlines are quoted per RFC 4180; embedded double-quotes are escaped as "".
    /// </summary>
    private static string BuildRow(IEnumerable<string> fields, char delimiter)
    {
        var parts = fields.Select(f => NeedsQuoting(f, delimiter) ? QuoteField(f) : f);
        return string.Join(delimiter, parts);
    }

    private static bool NeedsQuoting(string field, char delimiter)
        => field.Contains(delimiter) || field.Contains('"') || field.Contains('\n') || field.Contains('\r');

    private static string QuoteField(string field)
        => $"\"{field.Replace("\"", "\"\"")}\"";
}
