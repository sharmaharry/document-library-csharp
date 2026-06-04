using System.IO.Compression;
using System.Text;
using DocumentLibrary.Core.Models;

namespace DocumentLibrary.Core.Ooxml;

/// <summary>
/// Builds a valid .xlsx (Office Open XML SpreadsheetML) file from scratch.
/// No third-party libraries — only System.IO.Compression.
/// Strings are stored in a shared-strings table; numbers are stored as inline values.
/// </summary>
internal static class XlsxBuilder
{
    internal static byte[] Build(ExcelDocumentRequest request)
    {
        // Collect all string values into a shared-string table for proper xlsx compliance
        var sharedStrings = new List<string>();
        var sheetIndexes = new List<(string name, List<List<CellValue>> rows)>();

        foreach (var sheet in request.Sheets)
        {
            var rows = new List<List<CellValue>>();

            if (sheet.Headers.Count > 0)
            {
                var headerRow = sheet.Headers
                    .Select(h => new CellValue(h, GetOrAdd(sharedStrings, h), CellType.SharedString))
                    .ToList();
                rows.Add(headerRow);
            }

            foreach (var dataRow in sheet.Rows)
            {
                var cells = dataRow.Select(v =>
                {
                    if (double.TryParse(v, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out _))
                        return new CellValue(v, -1, CellType.Number);
                    return new CellValue(v, GetOrAdd(sharedStrings, v), CellType.SharedString);
                }).ToList();
                rows.Add(cells);
            }

            sheetIndexes.Add((sheet.SheetName, rows));
        }

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            OoxmlHelper.AddXmlEntry(zip, "[Content_Types].xml", ContentTypes(sheetIndexes.Count));
            OoxmlHelper.AddXmlEntry(zip, "_rels/.rels", RootRels());
            OoxmlHelper.AddXmlEntry(zip, "xl/_rels/workbook.xml.rels", WorkbookRels(sheetIndexes.Count));
            OoxmlHelper.AddXmlEntry(zip, "xl/workbook.xml", Workbook(sheetIndexes));
            OoxmlHelper.AddXmlEntry(zip, "xl/styles.xml", Styles());
            OoxmlHelper.AddXmlEntry(zip, "xl/sharedStrings.xml", SharedStrings(sharedStrings));
            OoxmlHelper.AddXmlEntry(zip, "docProps/core.xml", CoreProps(request.Author));
            OoxmlHelper.AddXmlEntry(zip, "docProps/app.xml", AppProps());

            for (int i = 0; i < sheetIndexes.Count; i++)
            {
                var (_, rows) = sheetIndexes[i];
                bool isHeader = request.Sheets[i].Headers.Count > 0;
                OoxmlHelper.AddXmlEntry(zip,
                    $"xl/worksheets/sheet{i + 1}.xml",
                    Worksheet(rows, isHeader));
            }
        }

        return ms.ToArray();
    }

    // ── XML parts ─────────────────────────────────────────────────────────────

    private static string ContentTypes(int sheetCount)
    {
        var sheets = new StringBuilder();
        for (int i = 1; i <= sheetCount; i++)
            sheets.Append($"""
                  <Override PartName="/xl/worksheets/sheet{i}.xml"
                            ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                """);

        return $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml"  ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml"
                        ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
              <Override PartName="/xl/styles.xml"
                        ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
              <Override PartName="/xl/sharedStrings.xml"
                        ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml"/>
              <Override PartName="/docProps/core.xml"
                        ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>
              <Override PartName="/docProps/app.xml"
                        ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/>
            {sheets}
            </Types>
            """;
    }

    private static string RootRels() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"
                        Target="xl/workbook.xml"/>
          <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties"
                        Target="docProps/core.xml"/>
          <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties"
                        Target="docProps/app.xml"/>
        </Relationships>
        """;

    private static string WorkbookRels(int sheetCount)
    {
        var rels = new StringBuilder();
        rels.Append("""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
            """);

        for (int i = 1; i <= sheetCount; i++)
            rels.Append($"""
                  <Relationship Id="rId{i}"
                    Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"
                    Target="worksheets/sheet{i}.xml"/>
                """);

        rels.Append($"""
              <Relationship Id="rId{sheetCount + 1}"
                Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings"
                Target="sharedStrings.xml"/>
              <Relationship Id="rId{sheetCount + 2}"
                Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"
                Target="styles.xml"/>
            </Relationships>
            """);

        return rels.ToString();
    }

    private static string Workbook(List<(string name, List<List<CellValue>> rows)> sheets)
    {
        var sheetEls = new StringBuilder();
        for (int i = 0; i < sheets.Count; i++)
            sheetEls.Append(
                $"""<sheet name="{OoxmlHelper.XmlEscape(sheets[i].name)}" sheetId="{i + 1}" r:id="rId{i + 1}"/>""");

        return $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                      xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <bookViews><workbookView xWindow="0" yWindow="0" windowWidth="16384" windowHeight="8192"/></bookViews>
              <sheets>{sheetEls}</sheets>
            </workbook>
            """;
    }

    private static string Styles() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <fonts count="3">
            <font><sz val="11"/><name val="Calibri"/></font>
            <font><b/><sz val="11"/><name val="Calibri"/></font>
            <font><b/><sz val="12"/><color rgb="FF2E4057"/><name val="Calibri"/></font>
          </fonts>
          <fills count="3">
            <fill><patternFill patternType="none"/></fill>
            <fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFC9D6DF"/></patternFill></fill>
          </fills>
          <borders count="2">
            <border><left/><right/><top/><bottom/><diagonal/></border>
            <border>
              <left style="thin"><color rgb="FF000000"/></left>
              <right style="thin"><color rgb="FF000000"/></right>
              <top style="thin"><color rgb="FF000000"/></top>
              <bottom style="thin"><color rgb="FF000000"/></bottom>
            </border>
          </borders>
          <cellStyleXfs count="1">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0"/>
          </cellStyleXfs>
          <cellXfs count="3">
            <!-- 0: default -->
            <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1"/>
            <!-- 1: header (bold + fill) -->
            <xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1">
              <alignment horizontal="center"/>
            </xf>
            <!-- 2: bold text -->
            <xf numFmtId="0" fontId="1" fillId="0" borderId="1" xfId="0" applyFont="1" applyBorder="1"/>
          </cellXfs>
        </styleSheet>
        """;

    private static string SharedStrings(List<string> strings)
    {
        var sb = new StringBuilder();
        sb.Append($"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                 count="{strings.Count}" uniqueCount="{strings.Count}">
            """);

        foreach (var s in strings)
            sb.Append($"<si><t>{OoxmlHelper.XmlEscape(s)}</t></si>");

        sb.Append("</sst>");
        return sb.ToString();
    }

    private static string Worksheet(List<List<CellValue>> rows, bool hasHeader)
    {
        var sb = new StringBuilder();
        sb.Append("""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
              <sheetData>
            """);

        for (int r = 0; r < rows.Count; r++)
        {
            sb.Append($"""<row r="{r + 1}">""");
            var rowData = rows[r];

            for (int c = 0; c < rowData.Count; c++)
            {
                var cell = rowData[c];
                var cellRef = OoxmlHelper.ColumnLetter(c) + (r + 1);
                // Style 1 = header, 0 = normal data
                int styleIndex = (hasHeader && r == 0) ? 1 : 0;

                if (cell.Type == CellType.Number)
                {
                    sb.Append($"""<c r="{cellRef}" s="{styleIndex}"><v>{OoxmlHelper.XmlEscape(cell.Raw)}</v></c>""");
                }
                else
                {
                    sb.Append($"""<c r="{cellRef}" t="s" s="{styleIndex}"><v>{cell.SharedStringIndex}</v></c>""");
                }
            }

            sb.Append("</row>");
        }

        sb.Append("""
              </sheetData>
            </worksheet>
            """);
        return sb.ToString();
    }

    private static string CoreProps(string author) =>
        $"""
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties"
                           xmlns:dc="http://purl.org/dc/elements/1.1/"
                           xmlns:dcterms="http://purl.org/dc/terms/"
                           xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
          <dc:creator>{OoxmlHelper.XmlEscape(author)}</dc:creator>
          <dcterms:created xsi:type="dcterms:W3CDTF">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</dcterms:created>
          <dcterms:modified xsi:type="dcterms:W3CDTF">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</dcterms:modified>
        </cp:coreProperties>
        """;

    private static string AppProps() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties">
          <Application>DocumentLibrary</Application>
        </Properties>
        """;

    // ── helpers ───────────────────────────────────────────────────────────────

    private static int GetOrAdd(List<string> list, string value)
    {
        int idx = list.IndexOf(value);
        if (idx >= 0) return idx;
        list.Add(value);
        return list.Count - 1;
    }

    private enum CellType { SharedString, Number }

    private readonly record struct CellValue(string Raw, int SharedStringIndex, CellType Type);
}
