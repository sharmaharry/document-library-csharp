using System.ComponentModel.DataAnnotations;

namespace DocumentLibrary.Api.Models;

// ── Word ──────────────────────────────────────────────────────────────────────

public sealed class CreateWordRequest
{
    [Required] public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public List<WordSectionDto> Sections { get; set; } = new();
    public string? Password { get; set; }
}

public sealed class WordSectionDto
{
    [Required] public string Heading { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public List<string> BulletPoints { get; set; } = new();
    public WordTableDto? Table { get; set; }
}

public sealed class WordTableDto
{
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}

// ── Excel ─────────────────────────────────────────────────────────────────────

public sealed class CreateExcelRequest
{
    public string Author { get; set; } = string.Empty;
    [Required, MinLength(1)] public List<ExcelSheetDto> Sheets { get; set; } = new();
    public string? Password { get; set; }
}

public sealed class ExcelSheetDto
{
    [Required] public string SheetName { get; set; } = "Sheet1";
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}

// ── CSV ───────────────────────────────────────────────────────────────────────

public sealed class CreateCsvRequest
{
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
    public string? Password { get; set; }
    public char Delimiter { get; set; } = ',';
}

// ── Shared ────────────────────────────────────────────────────────────────────

public sealed class ErrorResponse
{
    public string Error { get; init; } = string.Empty;
}
