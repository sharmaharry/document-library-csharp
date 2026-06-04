using DocumentLibrary.Api.Models;
using DocumentLibrary.Core.Documents;
using DocumentLibrary.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace DocumentLibrary.Api.Controllers;

[ApiController]
[Route("api/csv")]
[Produces("application/json")]
public sealed class CsvController : ControllerBase
{
    private readonly ICsvDocumentService _csvService;
    private readonly ILogger<CsvController> _logger;

    public CsvController(ICsvDocumentService csvService, ILogger<CsvController> logger)
    {
        _csvService = csvService;
        _logger = logger;
    }

    /// <summary>
    /// Creates a CSV document. If 'password' is set the CSV bytes are AES-256 encrypted;
    /// use POST /api/csv/remove-password to decrypt back to plaintext CSV.
    /// </summary>
    [HttpPost("create")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCsvRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "Invalid request." });

        var domainRequest = new CsvDocumentRequest
        {
            Headers = request.Headers,
            Rows = request.Rows,
            Password = request.Password,
            Delimiter = request.Delimiter
        };

        var bytes = await _csvService.CreateCsvAsync(domainRequest, ct);
        bool encrypted = !string.IsNullOrWhiteSpace(request.Password);

        return File(
            bytes,
            encrypted ? "application/octet-stream" : "text/csv",
            encrypted ? "data_encrypted.bin" : "data.csv");
    }

    /// <summary>
    /// Removes AES-256 password protection from a DocumentLibrary-encrypted CSV file.
    /// Upload via multipart/form-data: field 'file' + field 'password'.
    /// Returns the decrypted plaintext CSV bytes.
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
            var bytes = await _csvService.RemovePasswordAsync(stream, password, ct);
            var filename = Path.GetFileNameWithoutExtension(file.FileName) + "_decrypted.csv";
            return File(bytes, "text/csv", filename);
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
}
