namespace DocumentLibrary.Core.Models;

public sealed class CsvDocumentRequest
{
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
    /// <summary>When set, the output bytes will be AES-256 encrypted with this password.</summary>
    public string? Password { get; set; }
    public char Delimiter { get; set; } = ',';
}
