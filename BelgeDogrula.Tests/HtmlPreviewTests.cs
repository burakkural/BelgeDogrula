using System.Text;
using System.Xml;

namespace BelgeDogrula.Tests;

public class HtmlPreviewTests(ValidationTestFixture fixture) : IClassFixture<ValidationTestFixture>
{
    [Fact]
    public void EmbeddedXslt_InAdditionalDocumentReference_IsUsedForPreview()
    {
        const string customXslt = """
            <?xml version="1.0" encoding="UTF-8"?>
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                            xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">
              <xsl:output method="html" encoding="UTF-8"/>
              <xsl:template match="/">
                <html><body><h1 id="embedded-marker">GOMULU-XSLT-<xsl:value-of select="//cbc:ID[1]"/></h1></body></html>
              </xsl:template>
            </xsl:stylesheet>
            """;

        var base64Xslt = Convert.ToBase64String(Encoding.UTF8.GetBytes(customXslt));
        var invoiceXml = ValidationTestFixture.ReadTestData("TemelFaturaOrnegi.xml");
        var injection = $"""
            <cac:AdditionalDocumentReference>
                <cbc:ID>XSLT-01</cbc:ID>
                <cbc:IssueDate>2026-01-01</cbc:IssueDate>
                <cbc:DocumentType>XSLT</cbc:DocumentType>
                <cac:Attachment>
                    <cbc:EmbeddedDocumentBinaryObject mimeCode="application/xml" encodingCode="Base64" characterSetCode="UTF-8" filename="custom.xslt">{base64Xslt}</cbc:EmbeddedDocumentBinaryObject>
                </cac:Attachment>
            </cac:AdditionalDocumentReference>
            """;

        var modifiedXml = invoiceXml.Replace("<cac:Signature>", injection + "\n\t<cac:Signature>");
        var preview = fixture.HtmlPreview.GeneratePreview(modifiedXml, "Invoice");

        Assert.NotNull(preview);
        Assert.Equal("Belge İçi Gömülü XSLT", preview.XsltSource);
        Assert.Contains("GOMULU-XSLT-", preview.Html);
    }

    [Fact]
    public void InvoiceAndDespatchWithoutEmbeddedXslt_FallBackToGibDefaultXslt()
    {
        var invoiceXml = ValidationTestFixture.ReadTestData("TemelFaturaOrnegi.xml");
        var invoicePreview = fixture.HtmlPreview.GeneratePreview(invoiceXml, "Invoice");

        Assert.NotNull(invoicePreview);
        Assert.Equal("GİB Varsayılan (general.xslt)", invoicePreview.XsltSource);
        Assert.Contains("<html", invoicePreview.Html, StringComparison.OrdinalIgnoreCase);

        var despatchXml = ValidationTestFixture.ReadTestData("Irsaliye-Ornek1.xml");
        var despatchPreview = fixture.HtmlPreview.GeneratePreview(despatchXml, "DespatchAdvice");

        Assert.NotNull(despatchPreview);
        Assert.Equal("GİB Varsayılan (irsaliye.xslt)", despatchPreview.XsltSource);
        Assert.Contains("<html", despatchPreview.Html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomXmlAndXslt_RendersSanitizedHtml_AndBlocksXxe()
    {
        var invoiceXml = ValidationTestFixture.ReadTestData("TemelFaturaOrnegi.xml");
        const string xslt = """
            <?xml version="1.0" encoding="UTF-8"?>
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                            xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">
              <xsl:output method="html" encoding="UTF-8"/>
              <xsl:template match="/">
                <html><body><script>alert(1)</script><p onclick="bad()">ID:<xsl:value-of select="//cbc:ID[1]"/></p></body></html>
              </xsl:template>
            </xsl:stylesheet>
            """;

        var html = fixture.HtmlPreview.RenderCustomXslt(invoiceXml, xslt);
        Assert.Contains("ID:", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick=", html, StringComparison.OrdinalIgnoreCase);

        const string xxeXslt = """
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE foo [ <!ENTITY xxe SYSTEM "file:///etc/passwd"> ]>
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
              <xsl:template match="/"><html><body>&xxe;</body></html></xsl:template>
            </xsl:stylesheet>
            """;

        Assert.Throws<XmlException>(() => fixture.HtmlPreview.RenderCustomXslt(invoiceXml, xxeXslt));
    }
}
