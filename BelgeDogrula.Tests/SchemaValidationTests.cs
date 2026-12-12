using System.Xml;
using BelgeDogrula.Core.Services;

namespace BelgeDogrula.Tests;

public class SchemaValidationTests(ValidationTestFixture fixture) : IClassFixture<ValidationTestFixture>
{
    private const string InvoiceNs = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private const string DespatchNs = "urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2";

    [Fact]
    public void ValidGibInvoice_PassesSchemaValidation()
    {
        var xml = ValidationTestFixture.ReadTestData("1_TEMEL_FATURA.xml");
        var issues = fixture.SchemaValidator.Validate(xml, InvoiceNs);
        Assert.DoesNotContain(issues, i => i.Severity == "Error");
    }

    [Fact]
    public void ValidGibDespatch_PassesSchemaValidation()
    {
        var xml = ValidationTestFixture.ReadTestData("Irsaliye-Ornek1.xml");
        var issues = fixture.SchemaValidator.Validate(xml, DespatchNs);
        Assert.DoesNotContain(issues, i => i.Severity == "Error");
    }

    [Fact]
    public void InvalidInvoice_ReturnsLineNumberAndError()
    {
        var xml = ValidationTestFixture.ReadTestData("1_TEMEL_FATURA.xml");
        var broken = xml.Replace("<cbc:ID>GIB202", "<cbc:InvalidTag>GIB202").Replace("</cbc:ID>", "</cbc:InvalidTag>");
        if (broken == xml)
        {
            broken = xml.Replace("<cbc:IssueDate>", "<cbc:UnknownElement>");
        }

        var issues = fixture.SchemaValidator.Validate(broken, InvoiceNs);
        Assert.NotEmpty(issues);
        Assert.Contains(issues, i => i.Severity == "Error" && i.LineNumber.HasValue);
    }

    [Fact]
    public void XxePayload_IsRejected()
    {
        var xxeXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE foo [ <!ENTITY xxe SYSTEM "file:///etc/passwd"> ]>
            <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2">
                <ID>&xxe;</ID>
            </Invoice>
            """;

        Assert.Throws<XmlException>(() => EnvelopeExtractorService.ParseSecureXml(xxeXml));
    }
}
