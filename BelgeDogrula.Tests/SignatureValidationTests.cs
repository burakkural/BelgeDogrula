using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace BelgeDogrula.Tests;

public class SignatureValidationTests(ValidationTestFixture fixture) : IClassFixture<ValidationTestFixture>
{
    [Fact]
    public void SignedXml_ValidatesCryptographically_AndDetectsTampering()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=Test Mali Muhur, O=Test A.S., SERIALNUMBER=1234567890", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));

        var doc = new XmlDocument { PreserveWhitespace = true };
        doc.LoadXml("""
            <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
                     xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">
                <cbc:ID>TST2026000000001</cbc:ID>
            </Invoice>
            """);

        var signedXml = new SignedXml(doc) { SigningKey = rsa };
        var reference = new Reference { Uri = "" };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        signedXml.AddReference(reference);

        var keyInfo = new KeyInfo();
        keyInfo.AddClause(new KeyInfoX509Data(cert));
        signedXml.KeyInfo = keyInfo;
        signedXml.ComputeSignature();

        doc.DocumentElement!.AppendChild(doc.ImportNode(signedXml.GetXml(), true));
        var signedContent = doc.OuterXml;

        var validResult = fixture.SignatureValidator.Validate(signedContent);
        Assert.True(validResult.HasSignature);
        Assert.True(validResult.IsCryptographicallyValid);
        Assert.Equal("Test Mali Muhur", validResult.Certificate?.CommonName);

        // Tamper 1 character inside signed payload
        var tampered = signedContent.Replace("TST2026000000001", "TST2026000000002");
        var invalidResult = fixture.SignatureValidator.Validate(tampered);
        Assert.True(invalidResult.HasSignature);
        Assert.False(invalidResult.IsCryptographicallyValid);
    }
}
