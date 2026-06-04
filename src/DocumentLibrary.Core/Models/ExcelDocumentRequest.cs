namespace DocumentLibrary.Core.Models;

public sealed class ExcelDocumentRequest
{
    public string Author { get; set; } = string.Empty;
    public List<ExcelSheetRequest> Sheets { get; set; } = new();
    /// <summary>When set, the output bytes will be AES-256 encrypted with this password.</summary>
    public string? Password { get; set; }
}

public sealed class ExcelSheetRequest
{
    public string SheetName { get; set; } = "Sheet1";
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}
