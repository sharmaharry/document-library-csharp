using System.Security.Cryptography;
using System.Text;
using DocumentLibrary.Core.Documents;
using DocumentLibrary.Core.Encryption;
using DocumentLibrary.Core.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DocumentLibrary.Tests;

public sealed class CsvDocumentServiceTests
{
    private readonly CsvDocumentService _sut = new(NullLogger<CsvDocumentService>.Instance);

    [Fact]
    public async Task CreateCsvAsync_NoPassword_ReturnsPlaintextCsv()
    {
        var request = new CsvDocumentRequest
        {
            Headers = ["Name", "Age", "City"],
            Rows =
            [
                ["Alice", "30", "London"],
                ["Bob", "25", "New York"]
            ]
        };

        var bytes = await _sut.CreateCsvAsync(request);
        var text = Encoding.UTF8.GetString(bytes);

        text.Should().Contain("Name,Age,City");
        text.Should().Contain("Alice");
        text.Should().Contain("Bob");
    }

    [Fact]
    public async Task CreateCsvAsync_FieldWithDelimiter_IsQuotedPerRfc4180()
    {
        var request = new CsvDocumentRequest
        {
            Headers = ["Description"],
            Rows = [["Hello, world"]]
        };

        var bytes = await _sut.CreateCsvAsync(request);
        var text = Encoding.UTF8.GetString(bytes);
        text.Should().Contain("\"Hello, world\"");
    }

    [Fact]
    public async Task CreateCsvAsync_FieldWithEmbeddedQuote_IsDoubledPerRfc4180()
    {
        var request = new CsvDocumentRequest
        {
            Headers = ["Note"],
            Rows = [["She said \"hello\""]]
        };

        var bytes = await _sut.CreateCsvAsync(request);
        var text = Encoding.UTF8.GetString(bytes);
        text.Should().Contain("\"She said \"\"hello\"\"\"");
    }

    [Fact]
    public async Task CreateCsvAsync_CustomDelimiter_UsesCorrectSeparator()
    {
        var request = new CsvDocumentRequest
        {
            Headers = ["A", "B"],
            Rows = [["1", "2"]],
            Delimiter = ';'
        };

        var bytes = await _sut.CreateCsvAsync(request);
        var text = Encoding.UTF8.GetString(bytes);
        text.Should().Contain("A;B");
        text.Should().Contain("1;2");
    }

    [Fact]
    public async Task CreateCsvAsync_WithPassword_ReturnsEncryptedBlob()
    {
        var request = new CsvDocumentRequest
        {
            Headers = ["Secret"],
            Rows = [["TopSecret"]],
            Password = "StrongPass!1"
        };

        var bytes = await _sut.CreateCsvAsync(request);
        var text = Encoding.UTF8.GetString(bytes);

        AesFileEncryption.IsEncrypted(bytes).Should().BeTrue();
        text.Should().NotContain("TopSecret");
    }

    [Fact]
    public async Task RemovePasswordAsync_EncryptedFile_ReturnsOriginalCsv()
    {
        const string password = "MyPass!99";
        var request = new CsvDocumentRequest
        {
            Headers = ["Col1", "Col2"],
            Rows = [["Hello", "World"]],
            Password = password
        };

        var encrypted = await _sut.CreateCsvAsync(request);
        using var stream = new MemoryStream(encrypted);
        var decrypted = await _sut.RemovePasswordAsync(stream, password);

        var text = Encoding.UTF8.GetString(decrypted);
        text.Should().Contain("Col1,Col2");
        text.Should().Contain("Hello,World");
    }

    [Fact]
    public async Task RemovePasswordAsync_WrongPassword_ThrowsCryptographicException()
    {
        var encrypted = await _sut.CreateCsvAsync(new CsvDocumentRequest
        {
            Headers = ["X"], Rows = [["1"]], Password = "correct"
        });

        using var stream = new MemoryStream(encrypted);
        var act = () => _sut.RemovePasswordAsync(stream, "wrong");
        await act.Should().ThrowAsync<CryptographicException>();
    }

    [Fact]
    public async Task CreateCsvAsync_NullRequest_ThrowsArgumentNullException()
    {
        var act = () => _sut.CreateCsvAsync(null!);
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
}
