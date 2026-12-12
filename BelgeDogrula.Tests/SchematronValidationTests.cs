namespace BelgeDogrula.Tests;

public class SchematronValidationTests(ValidationTestFixture fixture) : IClassFixture<ValidationTestFixture>
{
    [Fact]
    public void GibPackage_LoadsAndCompilesSchematron()
    {
        var info = fixture.PackageManager.GetPackageInfo();
        Assert.True(info.IsLoaded, info.LoadError);
        Assert.True(info.SchemaCount >= 5);
        Assert.NotNull(info.SchematronLastModifiedUtc);
    }

    [Fact]
    public void ValidGibInvoice_PassesSchematronValidation()
    {
        var xml = ValidationTestFixture.ReadTestData("TemelFaturaOrnegi.xml")
            .Replace("<cbc:ID>GIB20090000000001</cbc:ID>", "<cbc:ID>GIB2009000000001</cbc:ID>")
            .Replace("<cbc:ID schemeID=\"TCKN\">1234567890</cbc:ID>", "<cbc:ID schemeID=\"TCKN\">12345678901</cbc:ID>");
        var issues = fixture.SchematronValidator.Validate(xml, "TEMELFATURA");
        Assert.DoesNotContain(issues, i => i.Severity == "Error");
    }

    [Fact]
    public void BrokenSchematronRule_ReportsTurkishErrorWithLineNumber()
    {
        var xml = ValidationTestFixture.ReadTestData("TemelFaturaOrnegi.xml");
        var corrupted = xml.Replace("<cbc:ProfileID>TEMELFATURA</cbc:ProfileID>", "<cbc:ProfileID>GECERSIZ_SENARYO</cbc:ProfileID>");
        var issues = fixture.SchematronValidator.Validate(corrupted, "GECERSIZ_SENARYO");

        Assert.Contains(issues, i => i.Severity == "Error" && i.LineNumber is > 0 && i.Message.Contains("ProfileID", StringComparison.OrdinalIgnoreCase));
    }
}
