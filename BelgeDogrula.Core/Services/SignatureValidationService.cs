using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;
using BelgeDogrula.Core.Models;

namespace BelgeDogrula.Core.Services;

public sealed class SignatureValidationService
{
    private const string XmlDsigNs = "http://www.w3.org/2000/09/xmldsig#";
    private const string Xades132Ns = "http://uri.etsi.org/01903/v1.3.2#";

    public SignatureValidationResult Validate(string xmlContent)
    {
        var result = new SignatureValidationResult();

        var xmlDoc = new XmlDocument
        {
            PreserveWhitespace = true,
            XmlResolver = null
        };

        using (var sr = new StringReader(xmlContent))
        using (var reader = XmlReader.Create(sr, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        }))
        {
            xmlDoc.Load(reader);
        }

        var nsmgr = new XmlNamespaceManager(xmlDoc.NameTable);
        nsmgr.AddNamespace("ds", XmlDsigNs);
        nsmgr.AddNamespace("xades", Xades132Ns);

        var signatureNode = xmlDoc.SelectSingleNode("//ds:Signature", nsmgr) as XmlElement;
        if (signatureNode is null)
        {
            result.HasSignature = false;
            result.Warnings.Add("Belgede XML dijital imza (<ds:Signature>) bulunamadı.");
            return result;
        }

        result.HasSignature = true;

        try
        {
            var signedXml = new UblSignedXml(xmlDoc);
            signedXml.LoadXml(signatureNode);

            result.SignatureMethod = signedXml.SignatureMethod;

            var cert = ExtractCertificate(signedXml);
            if (cert is null)
            {
                result.Errors.Add("İmza içinde X.509 sertifikası (<ds:X509Certificate>) bulunamadı.");
                return result;
            }

            result.Certificate = BuildCertificateInfo(cert);
            result.Checks.Add($"Sertifika bulundu: {result.Certificate.CommonName ?? result.Certificate.SubjectName}");

            // 1. Kriptografik bütünlük kontrolü
            var cryptoValid = signedXml.CheckSignature(cert, verifySignatureOnly: true);
            result.IsCryptographicallyValid = cryptoValid;
            if (cryptoValid)
            {
                result.Checks.Add("XMLDSig kriptografik imza ve özet (digest) bütünlüğü geçerli.");
            }
            else
            {
                result.Errors.Add("XMLDSig kriptografik doğrulama başarısız! Belge imzalandıktan sonra değiştirilmiş olabilir.");
            }

            // 2. Sertifika geçerlilik tarihleri
            var now = DateTimeOffset.UtcNow;
            var notBefore = new DateTimeOffset(cert.NotBefore.ToUniversalTime(), TimeSpan.Zero);
            var notAfter = new DateTimeOffset(cert.NotAfter.ToUniversalTime(), TimeSpan.Zero);
            result.IsCertificateTimeValid = now >= notBefore && now <= notAfter;
            if (result.IsCertificateTimeValid)
            {
                result.Checks.Add($"Sertifika tarih aralığı geçerli ({notBefore:yyyy-MM-dd} – {notAfter:yyyy-MM-dd}).");
            }
            else
            {
                result.Warnings.Add($"Sertifika geçerlilik süresi dışında ({notBefore:yyyy-MM-dd} – {notAfter:yyyy-MM-dd}).");
            }

            // 3. Çevrimdışı sertifika zinciri
            using var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
            result.IsChainValid = chain.Build(cert);
            if (result.IsChainValid)
            {
                result.Checks.Add("Sertifika güven zinciri yerel kök sertifikalara göre doğrulandı.");
            }
            else
            {
                var statusText = string.Join("; ", chain.ChainStatus.Select(s => s.StatusInformation.Trim()).Where(s => !string.IsNullOrEmpty(s)));
                result.Warnings.Add($"Sertifika zinciri tam doğrulanamadı (çevrimdışı mod): {statusText}");
            }

            // 4. XAdES yapısal kontrol
            ValidateXades(signatureNode, nsmgr, cert, result);
        }
        catch (Exception ex)
        {
            result.Errors.Add($"İmza doğrulama sırasında hata: {ex.Message}");
        }

        return result;
    }

    private static X509Certificate2? ExtractCertificate(SignedXml signedXml)
    {
        if (signedXml.KeyInfo is null) return null;

        foreach (KeyInfoClause clause in signedXml.KeyInfo)
        {
            if (clause is KeyInfoX509Data x509Data && x509Data.Certificates is { Count: > 0 })
            {
                return x509Data.Certificates[0] as X509Certificate2;
            }
        }

        return null;
    }

    private static CertificateInfo BuildCertificateInfo(X509Certificate2 cert)
    {
        var subjectParts = ParseDistinguishedName(cert.Subject);
        return new CertificateInfo
        {
            SubjectName = cert.Subject,
            CommonName = subjectParts.GetValueOrDefault("CN"),
            SerialOrTaxId = subjectParts.GetValueOrDefault("SERIALNUMBER"),
            Organization = subjectParts.GetValueOrDefault("O"),
            IssuerName = cert.Issuer,
            NotBefore = new DateTimeOffset(cert.NotBefore.ToUniversalTime(), TimeSpan.Zero),
            NotAfter = new DateTimeOffset(cert.NotAfter.ToUniversalTime(), TimeSpan.Zero),
            Thumbprint = cert.Thumbprint,
            SerialNumber = cert.SerialNumber
        };
    }

    private static void ValidateXades(
        XmlElement signatureNode,
        XmlNamespaceManager nsmgr,
        X509Certificate2 cert,
        SignatureValidationResult result)
    {
        var signedProps = signatureNode.SelectSingleNode(".//xades:SignedProperties", nsmgr);
        if (signedProps is null)
        {
            result.IsXadesValid = false;
            result.Warnings.Add("XAdES <xades:SignedProperties> düğümü bulunamadı (yalnızca temel XMLDSig).");
            return;
        }

        var signingTimeNode = signedProps.SelectSingleNode(".//xades:SigningTime", nsmgr);
        if (signingTimeNode is not null)
        {
            result.SigningTime = signingTimeNode.InnerText.Trim();
            result.Checks.Add($"XAdES SigningTime: {result.SigningTime}");
        }
        else
        {
            result.Warnings.Add("XAdES <xades:SigningTime> alanı bulunamadı.");
        }

        var certDigestNode = signedProps.SelectSingleNode(".//xades:SigningCertificate//ds:DigestValue", nsmgr)
                             ?? signedProps.SelectSingleNode(".//xades:SigningCertificateV2//ds:DigestValue", nsmgr);
        var digestAlgNode = signedProps.SelectSingleNode(".//xades:SigningCertificate//ds:DigestMethod", nsmgr)
                            ?? signedProps.SelectSingleNode(".//xades:SigningCertificateV2//ds:DigestMethod", nsmgr);

        if (certDigestNode is null)
        {
            result.IsXadesValid = false;
            result.Warnings.Add("XAdES SigningCertificate özeti (DigestValue) bulunamadı.");
            return;
        }

        var expectedBase64 = certDigestNode.InnerText.Trim();
        var algUri = digestAlgNode?.Attributes?["Algorithm"]?.Value ?? "";
        byte[] computedHash = algUri.Contains("sha1", StringComparison.OrdinalIgnoreCase)
            ? SHA1.HashData(cert.RawData)
            : algUri.Contains("sha512", StringComparison.OrdinalIgnoreCase)
                ? SHA512.HashData(cert.RawData)
                : SHA256.HashData(cert.RawData);

        var actualBase64 = Convert.ToBase64String(computedHash);
        if (string.Equals(expectedBase64, actualBase64, StringComparison.Ordinal))
        {
            result.IsXadesValid = true;
            result.Checks.Add("XAdES SigningCertificate özeti imzalayan sertifika ile birebir eşleşiyor.");
        }
        else
        {
            result.IsXadesValid = false;
            result.Errors.Add("XAdES SigningCertificate özeti imzalayan sertifika ile eşleşmiyor!");
        }
    }

    private static Dictionary<string, string> ParseDistinguishedName(string dn)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in dn.Split(','))
        {
            var idx = part.IndexOf('=');
            if (idx <= 0) continue;
            var key = part[..idx].Trim();
            var val = part[(idx + 1)..].Trim().Trim('"');
            dict.TryAdd(key, val);
        }
        return dict;
    }

    private sealed class UblSignedXml(XmlDocument doc) : SignedXml(doc)
    {
        public override XmlElement? GetIdElement(XmlDocument? document, string idValue)
        {
            var standard = base.GetIdElement(document, idValue);
            if (standard is not null) return standard;

            if (document is null || string.IsNullOrEmpty(idValue)) return null;

            return document.SelectSingleNode($"//*[@Id='{EscapeXPath(idValue)}']") as XmlElement
                   ?? document.SelectSingleNode($"//*[@id='{EscapeXPath(idValue)}']") as XmlElement
                   ?? document.SelectSingleNode($"//*[@ID='{EscapeXPath(idValue)}']") as XmlElement;
        }

        private static string EscapeXPath(string val) => val.Replace("'", "");
    }
}
