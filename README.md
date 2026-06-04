# DocumentLibrary

A **zero-dependency** C# library and REST API for creating Word (.docx), Excel (.xlsx), and CSV documents **entirely from scratch**, with AES-256 password protection/removal for all three formats.

No third-party document libraries. All OOXML (docx/xlsx) generation uses only `System.IO.Compression` + manual XML. Password protection uses `System.Security.Cryptography` (AES-256-CBC, PBKDF2 key derivation).

## Project Structure

```
DocumentLibrary.sln
├── src/
│   ├── DocumentLibrary.Core/                    ← Zero-dependency core library
│   │   ├── Encryption/
│   │   │   └── AesFileEncryption.cs             ← AES-256-CBC engine (PBKDF2 key derivation)
│   │   ├── Ooxml/
│   │   │   ├── OoxmlHelper.cs                   ← ZIP entry writer, XML escaping, column letters
│   │   │   ├── DocxBuilder.cs                   ← Builds .docx ZIP from scratch
│   │   │   └── XlsxBuilder.cs                  ← Builds .xlsx ZIP + shared-string table from scratch
│   │   ├── Documents/
│   │   │   ├── IWordDocumentService.cs / WordDocumentService.cs
│   │   │   ├── IExcelDocumentService.cs / ExcelDocumentService.cs
│   │   │   └── ICsvDocumentService.cs / CsvDocumentService.cs  ← RFC 4180 CSV with quoting
│   │   ├── Models/
│   │   │   ├── WordDocumentRequest.cs
│   │   │   ├── ExcelDocumentRequest.cs
│   │   │   └── CsvDocumentRequest.cs
│   │   └── ServiceCollectionExtensions.cs       ← AddDocumentLibrary() DI extension
│   └── DocumentLibrary.Api/                     ← ASP.NET Core 8 Web API + Swagger
│       ├── Controllers/
│       │   ├── WordController.cs
│       │   ├── ExcelController.cs
│       │   └── CsvController.cs
│       ├── Models/ApiModels.cs
│       └── Program.cs
└── tests/
    └── DocumentLibrary.Tests/                   ← xUnit tests (FluentAssertions)
        ├── AesFileEncryptionTests.cs
        ├── WordDocumentServiceTests.cs
        ├── ExcelDocumentServiceTests.cs
        └── CsvDocumentServiceTests.cs
```

## Dependencies

| Project | NuGet packages |
|---------|---------------|
| `DocumentLibrary.Core` | `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions` |
| `DocumentLibrary.Api` | `Swashbuckle.AspNetCore` |
| `DocumentLibrary.Tests` | `xunit`, `FluentAssertions` |

**No Spire, no ClosedXML, no NPOI, no DocumentFormat.OpenXml** — every byte of docx/xlsx XML is hand-built.

## API Endpoints

### Word
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/word/create` | Create a `.docx` file |
| `POST` | `/api/word/remove-password` | Decrypt a password-protected Word file |

### Excel
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/excel/create` | Create an `.xlsx` workbook |
| `POST` | `/api/excel/remove-password` | Decrypt a password-protected Excel file |

### CSV
| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/csv/create` | Create a CSV (optionally encrypted) |
| `POST` | `/api/csv/remove-password` | Decrypt an encrypted CSV |

## Quick Start

### Register services
```csharp
builder.Services.AddDocumentLibrary();
```

### Create a Word document
```csharp
var request = new WordDocumentRequest
{
    Title = "Quarterly Report",
    Author = "Alice",
    Sections =
    [
        new WordSection
        {
            Heading = "Summary",
            Body = "Revenue grew 15% YoY.",
            BulletPoints = ["EMEA +20%", "APAC +10%"],
            Table = new WordTable
            {
                Headers = ["Region", "Revenue"],
                Rows = [["EMEA", "$1.2M"], ["APAC", "$900K"]]
            }
        }
    ],
    Password = "optional-secret"   // omit for no encryption
};

byte[] docxBytes = await wordService.CreateDocumentAsync(request);
```

### Remove password from a Word document
```csharp
byte[] decryptedDocx = await wordService.RemovePasswordAsync(fileStream, "optional-secret");
```

### Create an Excel workbook
```csharp
var request = new ExcelDocumentRequest
{
    Author = "Finance Team",
    Sheets =
    [
        new ExcelSheetRequest
        {
            SheetName = "Q1 Sales",
            Headers = ["Product", "Units", "Revenue"],
            Rows = [["Widget A", "100", "1000"], ["Widget B", "200", "3000"]]
        }
    ]
};
byte[] xlsxBytes = await excelService.CreateWorkbookAsync(request);
```

### Create an encrypted CSV
```csharp
var request = new CsvDocumentRequest
{
    Headers = ["Name", "Email"],
    Rows = [["Alice", "alice@example.com"]],
    Password = "my-secret",
    Delimiter = ','
};
byte[] encrypted = await csvService.CreateCsvAsync(request);

// Later, decrypt:
byte[] csv = await csvService.RemovePasswordAsync(encryptedStream, "my-secret");
```

## REST Examples (curl)

### Create Word
```bash
curl -X POST http://localhost:5000/api/word/create \
  -H "Content-Type: application/json" \
  -d '{"title":"Hello","author":"Bob","sections":[{"heading":"Intro","body":"World"}]}' \
  --output hello.docx
```

### Remove password (Word / Excel / CSV — same pattern)
```bash
curl -X POST http://localhost:5000/api/word/remove-password \
  -F "file=@hello_encrypted.bin" \
  -F "password=optional-secret" \
  --output hello_unlocked.docx
```

### Create Excel
```bash
curl -X POST http://localhost:5000/api/excel/create \
  -H "Content-Type: application/json" \
  -d '{"sheets":[{"sheetName":"Data","headers":["A","B"],"rows":[["1","2"]]}]}' \
  --output data.xlsx
```

## Password Protection Details

All three formats share the same encryption scheme, implemented in `AesFileEncryption.cs`:

| Property | Value |
|----------|-------|
| Algorithm | AES-256-CBC |
| Key derivation | PBKDF2 (RFC 2898), SHA-256, 120 000 iterations |
| Salt | 16 bytes, random per file |
| IV | 16 bytes, random per file |
| File header | 4-byte magic `DLIB` + salt + IV |

Encrypted file layout: `[DLIB 4B][salt 16B][IV 16B][ciphertext]`

## Running Tests
```bash
dotnet test tests/DocumentLibrary.Tests
```

## Building
```bash
dotnet build DocumentLibrary.sln
```
