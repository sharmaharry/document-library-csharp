using System.IO.Compression;
using System.Text;
using System.Xml;

namespace DocumentLibrary.Core.Ooxml;

/// <summary>
/// Low-level helpers for writing files into OOXML ZIP archives.
/// </summary>
internal static class OoxmlHelper
{
    internal static void AddXmlEntry(ZipArchive zip, string path, string xml)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = Encoding.UTF8.GetBytes(xml);
        stream.Write(bytes, 0, bytes.Length);
    }

    /// <summary>Escapes characters that are invalid in XML text content.</summary>
    internal static string XmlEscape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    /// <summary>Converts a zero-based column index to an Excel column letter (0→A, 25→Z, 26→AA …).</summary>
    internal static string ColumnLetter(int col)
    {
        var sb = new StringBuilder();
        col++;
        while (col > 0)
        {
            col--;
            sb.Insert(0, (char)('A' + col % 26));
            col /= 26;
        }
        return sb.ToString();
    }
}
