using System.IO.Compression;
using System.Security.Cryptography;
using DocumentLibrary.Core.Documents;
using DocumentLibrary.Core.Encryption;
using DocumentLibrary.Core.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DocumentLibrary.Tests;

public sealed class ExcelDocumentServiceTests
{
    private readonly ExcelDocumentService _sut = new(NullLogger<ExcelDocumentService>.Instance);

    [Fact]
    public async Task CreateWorkbookAsync_NoPassword_ReturnsValidXlsx()
    {
        var request = BasicRequest();
        var bytes = await _sut.CreateWorkbookAsync(request);

        IsValidZip(bytes).Should().BeTrue("xlsx is an OOXML ZIP");
        ContainsZipEntry(bytes, "xl/workbook.xml").Should().BeTrue();
        ContainsZipEntry(bytes, "xl/worksheets/sheet1.xml").Should().BeTrue();
        ContainsZipEntry(bytes, "xl/sharedStrings.xml").Should().BeTrue();
    }

    [Fact]
    public async Task CreateWorkbookAsync_MultipleSheets_CreatesAllSheetFiles()
    {
        var request = new ExcelDocumentRequest
        {
            Author = "Tester",
            Sheets =
            [
                new ExcelSheetRequest { SheetName = "Q1", Headers = ["Month"], Rows = [["Jan"]] },
                new ExcelSheetRequest { SheetName = "Q2", Headers = ["Month"], Rows = [["Apr"]] }
            ]
        };

        var bytes = await _sut.CreateWorkbookAsync(request);
        ContainsZipEntry(bytes, "xl/worksheets/sheet1.xml").Should().BeTrue();
        ContainsZipEntry(bytes, "xl/worksheets/sheet2.xml").Should().BeTrue();

        var workbookXml = ReadZipEntry(bytes, "xl/workbook.xml");
        workbookXml.Should().Contain("Q1").And.Contain("Q2");
    }

    [Fact]
    public async Task CreateWorkbookAsync_DataIsStoredInSharedStrings()
    {
        var request = BasicRequest();
        var bytes = await _sut.CreateWorkbookAsync(request);

        var sharedStrings = ReadZipEntry(bytes, "xl/sharedStrings.xml");
        sharedStrings.Should().Contain("Product");
        sharedStrings.Should().Contain("Widget A");
    }

    [Fact]
    public async Task CreateWorkbookAsync_NumericValues_StoredAsNumbers()
    {
        var request = BasicRequest();
        var bytes = await _sut.CreateWorkbookAsync(request);
        var sheetXml = ReadZipEntry(bytes, "xl/worksheets/sheet1.xml");

        // Numeric cells must NOT carry t="s" (shared string type)
        sheetXml.Should().Contain("<v>100</v>");
    }

    [Fact]
    public async Task CreateWorkbookAsync_WithPassword_ReturnsEncryptedBlob()
    {
        var request = BasicRequest();
        request.Password = "Secure!2024";

        var bytes = await _sut.CreateWorkbookAsync(request);
        AesFileEncryption.IsEncrypted(bytes).Should().BeTrue();
        IsValidZip(bytes).Should().BeFalse();
    }

    [Fact]
    public async Task RemovePasswordAsync_EncryptedFile_ReturnsValidXlsx()
    {
        var request = BasicRequest();
        request.Password = "TestPass!9";

        var encrypted = await _sut.CreateWorkbookAsync(request);
        using var stream = new MemoryStream(encrypted);
        var decrypted = await _sut.RemovePasswordAsync(stream, "TestPass!9");

        IsValidZip(decrypted).Should().BeTrue();
        ContainsZipEntry(decrypted, "xl/workbook.xml").Should().BeTrue();
    }

    [Fact]
    public async Task RemovePasswordAsync_WrongPassword_ThrowsCryptographicException()
    {
        var encrypted = await _sut.CreateWorkbookAsync(BasicRequest() with { Password = "right" });
        using var stream = new MemoryStream(encrypted);
        var act = () => _sut.RemovePasswordAsync(stream, "wrong");
        await act.Should().ThrowAsync<CryptographicException>();
    }

    [Fact]
    public async Task CreateWorkbookAsync_NullRequest_ThrowsArgumentNullException()
    {
        var act = () => _sut.CreateWorkbookAsync(null!);
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static ExcelDocumentRequest BasicRequest() => new()
    {
        Author = "Tester",
        Sheets =
        [
            new ExcelSheetRequest
            {
                SheetName = "Sales",
                Headers = ["Product", "Units", "Revenue"],
                Rows =
                [
                    ["Widget A", "100", "1000.00"],
                    ["Widget B", "200", "3000.00"]
                ]
            }
        ]
    };

    private static bool IsValidZip(byte[] bytes)
    {
        try { using var _ = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read); return true; }
        catch { return false; }
    }

    private static bool ContainsZipEntry(byte[] bytes, string entryName)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        return zip.Entries.Any(e => e.FullName == entryName);
    }

    private static string ReadZipEntry(byte[] bytes, string entryName)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var entry = zip.GetEntry(entryName)!;
        using var reader = new System.IO.StreamReader(entry.Open());
        return reader.ReadToEnd();
    }
}
