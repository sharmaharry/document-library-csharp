namespace DocumentLibrary.Core.Models;

public sealed class WordDocumentRequest
{
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public List<WordSection> Sections { get; set; } = new();
    /// <summary>When set, the output bytes will be AES-256 encrypted with this password.</summary>
    public string? Password { get; set; }
}

public sealed class WordSection
{
    public string Heading { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public List<string> BulletPoints { get; set; } = new();
    public WordTable? Table { get; set; }
}

public sealed class WordTable
{
    public List<string> Headers { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}
