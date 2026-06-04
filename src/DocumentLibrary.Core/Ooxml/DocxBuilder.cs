using System.IO.Compression;
using System.Text;
using DocumentLibrary.Core.Models;

namespace DocumentLibrary.Core.Ooxml;

/// <summary>
/// Builds a valid .docx (Office Open XML) file from scratch.
/// No third-party libraries — only System.IO.Compression and System.Xml.
/// </summary>
internal static class DocxBuilder
{
    internal static byte[] Build(WordDocumentRequest request)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            OoxmlHelper.AddXmlEntry(zip, "[Content_Types].xml", ContentTypes());
            OoxmlHelper.AddXmlEntry(zip, "_rels/.rels", RootRels());
            OoxmlHelper.AddXmlEntry(zip, "word/_rels/document.xml.rels", DocumentRels());
            OoxmlHelper.AddXmlEntry(zip, "word/styles.xml", Styles());
            OoxmlHelper.AddXmlEntry(zip, "word/settings.xml", Settings());
            OoxmlHelper.AddXmlEntry(zip, "word/document.xml", Document(request));
            OoxmlHelper.AddXmlEntry(zip, "docProps/core.xml", CoreProps(request.Author, request.Title));
            OoxmlHelper.AddXmlEntry(zip, "docProps/app.xml", AppProps());
        }
        return ms.ToArray();
    }

    // ── XML parts ────────────────────────────────────────────────────────────

    private static string ContentTypes() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
          <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
          <Default Extension="xml"  ContentType="application/xml"/>
          <Override PartName="/word/document.xml"
                    ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
          <Override PartName="/word/styles.xml"
                    ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
          <Override PartName="/word/settings.xml"
                    ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml"/>
          <Override PartName="/docProps/core.xml"
                    ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>
          <Override PartName="/docProps/app.xml"
                    ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/>
        </Types>
        """;

    private static string RootRels() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"
                        Target="word/document.xml"/>
          <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties"
                        Target="docProps/core.xml"/>
          <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties"
                        Target="docProps/app.xml"/>
        </Relationships>
        """;

    private static string DocumentRels() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"
                        Target="styles.xml"/>
          <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings"
                        Target="settings.xml"/>
        </Relationships>
        """;

    private static string Styles() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
                  xmlns:w14="http://schemas.microsoft.com/office/word/2010/wordml">
          <w:style w:type="paragraph" w:default="1" w:styleId="Normal">
            <w:name w:val="Normal"/>
            <w:rPr><w:sz w:val="24"/></w:rPr>
          </w:style>
          <w:style w:type="paragraph" w:styleId="Heading1">
            <w:name w:val="heading 1"/>
            <w:basedOn w:val="Normal"/>
            <w:pPr><w:outlineLvl w:val="0"/></w:pPr>
            <w:rPr><w:b/><w:sz w:val="40"/><w:color w:val="2E4057"/></w:rPr>
          </w:style>
          <w:style w:type="paragraph" w:styleId="Heading2">
            <w:name w:val="heading 2"/>
            <w:basedOn w:val="Normal"/>
            <w:pPr><w:outlineLvl w:val="1"/></w:pPr>
            <w:rPr><w:b/><w:sz w:val="32"/><w:color w:val="048A81"/></w:rPr>
          </w:style>
          <w:style w:type="paragraph" w:styleId="ListBullet">
            <w:name w:val="List Bullet"/>
            <w:basedOn w:val="Normal"/>
            <w:pPr>
              <w:ind w:left="720" w:hanging="360"/>
            </w:pPr>
          </w:style>
          <w:style w:type="character" w:styleId="TableHeader">
            <w:name w:val="Table Header"/>
            <w:rPr><w:b/></w:rPr>
          </w:style>
        </w:styles>
        """;

    private static string Settings() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <w:settings xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
          <w:defaultTabStop w:val="720"/>
          <w:compat><w:compatSetting w:name="compatibilityMode" w:uri="http://schemas.microsoft.com/office/word" w:val="15"/></w:compat>
        </w:settings>
        """;

    private static string Document(WordDocumentRequest req)
    {
        const string wNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var sb = new StringBuilder();
        sb.Append("""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
                        xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <w:body>
            """);

        // Title
        AppendParagraph(sb, req.Title, "Heading1");

        foreach (var section in req.Sections)
        {
            if (!string.IsNullOrWhiteSpace(section.Heading))
                AppendParagraph(sb, section.Heading, "Heading2");

            if (!string.IsNullOrWhiteSpace(section.Body))
                AppendParagraph(sb, section.Body, "Normal");

            foreach (var bullet in section.BulletPoints)
                AppendBullet(sb, bullet);

            if (section.Table is { } table)
                AppendTable(sb, table);
        }

        // Section properties (page size A4)
        sb.Append("""
                <w:sectPr>
                  <w:pgSz w:w="11906" w:h="16838"/>
                  <w:pgMar w:top="1440" w:right="1440" w:bottom="1440" w:left="1440"/>
                </w:sectPr>
              </w:body>
            </w:document>
            """);

        return sb.ToString();
    }

    private static void AppendParagraph(StringBuilder sb, string text, string styleId)
    {
        sb.Append($"""
            <w:p>
              <w:pPr><w:pStyle w:val="{styleId}"/></w:pPr>
              <w:r><w:t xml:space="preserve">{OoxmlHelper.XmlEscape(text)}</w:t></w:r>
            </w:p>
            """);
    }

    private static void AppendBullet(StringBuilder sb, string text)
    {
        sb.Append($"""
            <w:p>
              <w:pPr>
                <w:pStyle w:val="ListBullet"/>
                <w:numPr>
                  <w:ilvl w:val="0"/>
                  <w:numId w:val="1"/>
                </w:numPr>
              </w:pPr>
              <w:r>
                <w:t xml:space="preserve">• {OoxmlHelper.XmlEscape(text)}</w:t>
              </w:r>
            </w:p>
            """);
    }

    private static void AppendTable(StringBuilder sb, WordTable table)
    {
        sb.Append("""
            <w:tbl>
              <w:tblPr>
                <w:tblStyle w:val="TableGrid"/>
                <w:tblW w:w="0" w:type="auto"/>
                <w:tblBorders>
                  <w:top w:val="single" w:sz="4" w:color="auto"/>
                  <w:left w:val="single" w:sz="4" w:color="auto"/>
                  <w:bottom w:val="single" w:sz="4" w:color="auto"/>
                  <w:right w:val="single" w:sz="4" w:color="auto"/>
                  <w:insideH w:val="single" w:sz="4" w:color="auto"/>
                  <w:insideV w:val="single" w:sz="4" w:color="auto"/>
                </w:tblBorders>
              </w:tblPr>
            """);

        if (table.Headers.Count > 0)
        {
            sb.Append("<w:tr>");
            foreach (var h in table.Headers)
            {
                sb.Append($"""
                    <w:tc>
                      <w:tcPr><w:shd w:val="clear" w:color="auto" w:fill="C9D6DF"/></w:tcPr>
                      <w:p><w:r><w:rPr><w:b/></w:rPr><w:t>{OoxmlHelper.XmlEscape(h)}</w:t></w:r></w:p>
                    </w:tc>
                    """);
            }
            sb.Append("</w:tr>");
        }

        foreach (var row in table.Rows)
        {
            sb.Append("<w:tr>");
            foreach (var cell in row)
            {
                sb.Append($"""
                    <w:tc>
                      <w:p><w:r><w:t>{OoxmlHelper.XmlEscape(cell)}</w:t></w:r></w:p>
                    </w:tc>
                    """);
            }
            sb.Append("</w:tr>");
        }

        sb.Append("</w:tbl>");
        // Spacing after table
        sb.Append("<w:p><w:pPr><w:pStyle w:val=\"Normal\"/></w:pPr></w:p>");
    }

    private static string CoreProps(string author, string title) =>
        $"""
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties"
                           xmlns:dc="http://purl.org/dc/elements/1.1/"
                           xmlns:dcterms="http://purl.org/dc/terms/"
                           xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
          <dc:title>{OoxmlHelper.XmlEscape(title)}</dc:title>
          <dc:creator>{OoxmlHelper.XmlEscape(author)}</dc:creator>
          <dcterms:created xsi:type="dcterms:W3CDTF">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</dcterms:created>
          <dcterms:modified xsi:type="dcterms:W3CDTF">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</dcterms:modified>
        </cp:coreProperties>
        """;

    private static string AppProps() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties">
          <Application>DocumentLibrary</Application>
          <DocSecurity>0</DocSecurity>
        </Properties>
        """;
}
