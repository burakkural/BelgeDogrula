using System.Text;
using System.Xml;
using BelgeDogrula.Core.Models;

namespace BelgeDogrula.Tests;

public class TempCleanupTests(ValidationTestFixture fixture) : IClassFixture<ValidationTestFixture>
{
    [Fact]
    public async Task TempFiles_AreDeletedImmediatelyAfterSuccessAndFailure()
    {
        var xml = ValidationTestFixture.ReadTestData("1_TEMEL_FATURA.xml");
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(xml));

        await fixture.Orchestrator.ValidateAsync(
            ms,
            "1_TEMEL_FATURA.xml",
            new ValidationFlags { RunSchema = true, RunSchematron = false, RunSignature = false, GeneratePreview = false });

        if (Directory.Exists(fixture.TempRoot))
        {
            Assert.Empty(Directory.GetFileSystemEntries(fixture.TempRoot));
        }

        // Failure case (malformed XML)
        using var badMs = new MemoryStream(Encoding.UTF8.GetBytes("<not-closed>"));
        await Assert.ThrowsAsync<XmlException>(() => fixture.Orchestrator.ValidateAsync(
            badMs,
            "bad.xml",
            new ValidationFlags()));

        if (Directory.Exists(fixture.TempRoot))
        {
            Assert.Empty(Directory.GetFileSystemEntries(fixture.TempRoot));
        }
    }
}
