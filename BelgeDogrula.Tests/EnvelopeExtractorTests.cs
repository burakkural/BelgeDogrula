using System.IO.Compression;
using System.Text;
using BelgeDogrula.Core.Models;

namespace BelgeDogrula.Tests;

public class EnvelopeExtractorTests(ValidationTestFixture fixture) : IClassFixture<ValidationTestFixture>
{
    [Fact]
    public async Task SbdhEnvelopeXml_ExtractsInnerInvoice()
    {
        var xml = ValidationTestFixture.ReadTestData("1_TEMEL_FATURA_ZARF.xml");
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(xml));

        var result = await fixture.Orchestrator.ValidateAsync(
            ms,
            "1_TEMEL_FATURA_ZARF.xml",
            new ValidationFlags { RunSchema = true, RunSchematron = true, RunSignature = false, GeneratePreview = false });

        Assert.True(result.IsEnvelope);
        Assert.NotNull(result.EnvelopeMetadata);
        Assert.Single(result.Documents);
        Assert.Equal("e-Fatura", result.Documents[0].DocumentType);
        Assert.True(result.Documents[0].SchemaValid);
    }

    [Fact]
    public async Task ZipContainingSbdhEnvelope_ExtractsAndValidates()
    {
        var xml = ValidationTestFixture.ReadTestData("1_TEMEL_FATURA_ZARF.xml");
        using var zipMs = new MemoryStream();
        using (var archive = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry("zarf.xml");
            await using var entryStream = entry.Open();
            await entryStream.WriteAsync(Encoding.UTF8.GetBytes(xml));
        }

        zipMs.Position = 0;
        var result = await fixture.Orchestrator.ValidateAsync(
            zipMs,
            "zarf.zip",
            new ValidationFlags { RunSchema = true, RunSchematron = false, RunSignature = false, GeneratePreview = false });

        Assert.True(result.IsEnvelope);
        Assert.Single(result.Documents);
        Assert.True(result.Documents[0].SchemaValid);
    }
}
