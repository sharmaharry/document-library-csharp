using System.IO.Compression;
using System.Security.Cryptography;
using DocumentLibrary.Core.Documents;
using DocumentLibrary.Core.Encryption;
using DocumentLibrary.Core.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DocumentLibrary.Tests;

public sealed class WordDocumentServiceTests
{
    private readonly WordDocumentService _sut = new(NullLogger<WordDocumentService>.Instance);

    [Fact]
    public async Task CreateDocumentAsync_NoPassword_ReturnsValidDocx()
    {
        var request = BasicRequest();
        var bytes = await _sut.CreateDocumentAsync(request);

        IsValidZip(bytes).Should().BeTrue("docx is an OOXML ZIP");
        ContainsZipEntry(bytes, "word/document.xml").Should().BeTrue();
        ContainsZipEntry(bytes, "[Content_Types].xml").Should().BeTrue();
    }

    [Fact]
    public async Task CreateDocumentAsync_WithTable_IncludesTableXml()
    {
        var request = BasicRequest();
        request.Sections[0].Table = new WordTable
        {
            Headers = ["Name", "Score"],
            Rows = [["Alice", "95"], ["Bob", "87"]]
        };

        var bytes = await _sut.CreateDocumentAsync(request);
        var docXml = ReadZipEntry(bytes, "word/document.xml");
        docXml.Should().Contain("<w:tbl>");
        docXml.Should().Contain("Alice");
    }

    [Fact]
    public async Task CreateDocumentAsync_WithPassword_ReturnsEncryptedBlob()
    {
        var request = BasicRequest();
        request.Password = "Secret@123";

        var bytes = await _sut.CreateDocumentAsync(request);

        AesFileEncryption.IsEncrypted(bytes).Should().BeTrue();
        // Should NOT be a direct ZIP
        IsValidZip(bytes).Should().BeFalse();
    }

    [Fact]
    public async Task RemovePasswordAsync_EncryptedFile_ReturnsValidDocx()
    {
        var request = BasicRequest();
        request.Password = "TestPass!9";

        var encrypted = await _sut.CreateDocumentAsync(request);

        using var stream = new MemoryStream(encrypted);
        var decrypted = await _sut.RemovePasswordAsync(stream, "TestPass!9");

        IsValidZip(decrypted).Should().BeTrue();
        ContainsZipEntry(decrypted, "word/document.xml").Should().BeTrue();
    }

    [Fact]
    public async Task RemovePasswordAsync_WrongPassword_ThrowsCryptographicException()
    {
        var encrypted = await _sut.CreateDocumentAsync(BasicRequest() with { Password = "right" });
        using var stream = new MemoryStream(encrypted);
        var act = () => _sut.RemovePasswordAsync(stream, "wrong");
        await act.Should().ThrowAsync<CryptographicException>();
    }

    [Fact]
    public async Task CreateDocumentAsync_BulletPoints_IncludedInDocXml()
    {
        var request = BasicRequest();
        request.Sections[0].BulletPoints = ["First", "Second", "Third"];

        var bytes = await _sut.CreateDocumentAsync(request);
        var docXml = ReadZipEntry(bytes, "word/document.xml");
        docXml.Should().Contain("First").And.Contain("Second");
    }

    [Fact]
    public async Task CreateDocumentAsync_NullRequest_ThrowsArgumentNullException()
    {
        var act = () => _sut.CreateDocumentAsync(null!);
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task RemovePasswordAsync_NullStream_ThrowsArgumentNullException()
    {
        var act = () => _sut.RemovePasswordAsync(null!, "p");
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task RemovePasswordAsync_EmptyPassword_ThrowsArgumentException()
    {
        var act = () => _sut.RemovePasswordAsync(new MemoryStream(), "");
        await act.Should().ThrowAsync<ArgumentException>();
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static WordDocumentRequest BasicRequest() => new()
    {
        Title = "Test Document",
        Author = "Tester",
        Sections =
        [
            new WordSection { Heading = "Intro", Body = "Some body text." }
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
