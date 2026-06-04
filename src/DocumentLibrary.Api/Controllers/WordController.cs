using DocumentLibrary.Api.Models;
using DocumentLibrary.Core.Documents;
using DocumentLibrary.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace DocumentLibrary.Api.Controllers;

[ApiController]
[Route("api/word")]
[Produces("application/json")]
public sealed class WordController : ControllerBase
{
    private readonly IWordDocumentService _wordService;
    private readonly ILogger<WordController> _logger;

    public WordController(IWordDocumentService wordService, ILogger<WordController> logger)
    {
        _wordService = wordService;
        _logger = logger;
    }

    /// <summary>
    /// Creates a Word (.docx) document. If 'password' is set the response bytes are
    /// AES-256 encrypted; use POST /api/word/remove-password to decrypt.
    /// </summary>
    [HttpPost("create")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateWordRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "Invalid request." });

        var domainRequest = new WordDocumentRequest
        {
            Title = request.Title,
            Author = request.Author,
            Password = request.Password,
            Sections = request.Sections.Select(s => new WordSection
            {
                Heading = s.Heading,
                Body = s.Body,
                BulletPoints = s.BulletPoints,
                Table = s.Table is null ? null : new WordTable
                {
                    Headers = s.Table.Headers,
                    Rows = s.Table.Rows
                }
            }).ToList()
        };

        var bytes = await _wordService.CreateDocumentAsync(domainRequest, ct);
        bool encrypted = !string.IsNullOrWhiteSpace(request.Password);

        return File(
            bytes,
            encrypted ? "application/octet-stream" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            encrypted ? $"{Sanitize(request.Title)}_encrypted.bin" : $"{Sanitize(request.Title)}.docx");
    }

    /// <summary>
    /// Removes AES-256 password protection from a DocumentLibrary-encrypted Word file.
    /// Upload via multipart/form-data: field 'file' (the encrypted binary) + field 'password'.
    /// Returns the decrypted .docx bytes.
    /// </summary>
    [HttpPost("remove-password")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RemovePassword(IFormFile file, [FromForm] string password, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ErrorResponse { Error = "A non-empty file is required." });
        if (string.IsNullOrWhiteSpace(password))
            return BadRequest(new ErrorResponse { Error = "Password is required." });

        try
        {
            await using var stream = file.OpenReadStream();
            var bytes = await _wordService.RemovePasswordAsync(stream, password, ct);
            var filename = Path.GetFileNameWithoutExtension(file.FileName) + "_unlocked.docx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", filename);
        }
        catch (InvalidDataException ex)
        {
            return UnprocessableEntity(new ErrorResponse { Error = ex.Message });
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return UnprocessableEntity(new ErrorResponse { Error = "Decryption failed — incorrect password or corrupted file." });
        }
    }

    private static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var s = string.Concat(name.Select(c => invalid.Contains(c) ? '_' : c));
        return string.IsNullOrWhiteSpace(s) ? "document" : s;
    }
}
