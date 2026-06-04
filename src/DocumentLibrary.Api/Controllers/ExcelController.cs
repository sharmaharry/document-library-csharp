using DocumentLibrary.Api.Models;
using DocumentLibrary.Core.Documents;
using DocumentLibrary.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace DocumentLibrary.Api.Controllers;

[ApiController]
[Route("api/excel")]
[Produces("application/json")]
public sealed class ExcelController : ControllerBase
{
    private readonly IExcelDocumentService _excelService;
    private readonly ILogger<ExcelController> _logger;

    public ExcelController(IExcelDocumentService excelService, ILogger<ExcelController> logger)
    {
        _excelService = excelService;
        _logger = logger;
    }

    /// <summary>
    /// Creates an Excel (.xlsx) workbook. If 'password' is set the response bytes are
    /// AES-256 encrypted; use POST /api/excel/remove-password to decrypt.
    /// </summary>
    [HttpPost("create")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateExcelRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ErrorResponse { Error = "Invalid request." });

        var domainRequest = new ExcelDocumentRequest
        {
            Author = request.Author,
            Password = request.Password,
            Sheets = request.Sheets.Select(s => new ExcelSheetRequest
            {
                SheetName = s.SheetName,
                Headers = s.Headers,
                Rows = s.Rows
            }).ToList()
        };

        var bytes = await _excelService.CreateWorkbookAsync(domainRequest, ct);
        bool encrypted = !string.IsNullOrWhiteSpace(request.Password);
        var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        return File(
            bytes,
            encrypted ? "application/octet-stream" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            encrypted ? $"workbook_{stamp}_encrypted.bin" : $"workbook_{stamp}.xlsx");
    }

    /// <summary>
    /// Removes AES-256 password protection from a DocumentLibrary-encrypted Excel file.
    /// Upload via multipart/form-data: field 'file' + field 'password'.
    /// Returns the decrypted .xlsx bytes.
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
            var bytes = await _excelService.RemovePasswordAsync(stream, password, ct);
            var filename = Path.GetFileNameWithoutExtension(file.FileName) + "_unlocked.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename);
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
