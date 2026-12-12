using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;
using net.liberty_development.SaxonHE12s9apiExtensions;

namespace BelgeDogrula.Core.Services;

public sealed record PreviewResult(string Html, string XsltSource);

public sealed partial class HtmlPreviewService(GibPackageManager packageManager)
{
    [GeneratedRegex(@"<script\b[^>]*>[\s\S]*?</script>", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex ScriptTagRegex();

    [GeneratedRegex(@"\son\w+\s*=\s*(?:""[^""]*""|'[^']*'|[^\s>]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex InlineEventRegex();

    public PreviewResult? GeneratePreview(string xmlContent, string? rootLocalName)
    {
        try
        {
            var xDoc = EnvelopeExtractorService.ParseSecureXml(xmlContent);
            var xsltContent = ExtractEmbeddedXslt(xDoc);
            string xsltSource;

            if (!string.IsNullOrWhiteSpace(xsltContent))
            {
                xsltSource = "Belge İçi Gömülü XSLT";
            }
            else
            {
                var fallbackPath = packageManager.GetFallbackXsltPath(rootLocalName);
                if (fallbackPath is null) return null;

                xsltContent = File.ReadAllText(fallbackPath, Encoding.UTF8);
                xsltSource = $"GİB Varsayılan ({Path.GetFileName(fallbackPath)})";
            }

            if (string.IsNullOrWhiteSpace(xsltContent))
            {
                return null;
            }

            var html = TransformAndSanitize(xmlContent, xsltContent);
            return new PreviewResult(html, xsltSource);
        }
        catch
        {
            return null;
        }
    }

    public string RenderCustomXslt(string xmlContent, string xsltContent)
    {
        // Enforce XXE/DTD protection on both user-supplied XML and XSLT before transformation
        _ = EnvelopeExtractorService.ParseSecureXml(xmlContent);
        _ = EnvelopeExtractorService.ParseSecureXml(xsltContent);

        return TransformAndSanitize(xmlContent, xsltContent);
    }

    private string TransformAndSanitize(string xmlContent, string xsltContent)
    {
        var cleanXslt = xsltContent.TrimStart('\uFEFF');
        string rawHtml;
        try
        {
            rawHtml = TransformWithNetXslt(xmlContent, cleanXslt);
        }
        catch
        {
            rawHtml = TransformWithSaxon(xmlContent, cleanXslt);
        }

        return SanitizeHtml(rawHtml);
    }

    private static string? ExtractEmbeddedXslt(XDocument doc)
    {
        if (doc.Root is null) return null;

        var docRefs = doc.Root.Descendants()
            .Where(e => e.Name.LocalName == "AdditionalDocumentReference")
            .ToList();

        // Priority 1: <cbc:DocumentType>XSLT</cbc:DocumentType>
        foreach (var docRef in docRefs)
        {
            var docType = docRef.Elements().FirstOrDefault(e => e.Name.LocalName == "DocumentType")?.Value?.Trim();
            if (string.Equals(docType, "XSLT", StringComparison.OrdinalIgnoreCase))
            {
                var decoded = TryDecodeAttachment(docRef);
                if (!string.IsNullOrWhiteSpace(decoded)) return decoded;
            }
        }

        // Priority 2: DocumentTypeCode == "XSLT", filename *.xslt/*.xsl, or mimeCode containing xslt
        foreach (var docRef in docRefs)
        {
            var docTypeCode = docRef.Elements().FirstOrDefault(e => e.Name.LocalName == "DocumentTypeCode")?.Value?.Trim();
            var binaryObj = FindEmbeddedBinaryObject(docRef);
            if (binaryObj is null) continue;

            var filename = binaryObj.Attribute("filename")?.Value ?? "";
            var mime = binaryObj.Attribute("mimeCode")?.Value ?? "";

            if (string.Equals(docTypeCode, "XSLT", StringComparison.OrdinalIgnoreCase) ||
                filename.EndsWith(".xslt", StringComparison.OrdinalIgnoreCase) ||
                filename.EndsWith(".xsl", StringComparison.OrdinalIgnoreCase) ||
                mime.Contains("xslt", StringComparison.OrdinalIgnoreCase))
            {
                var decoded = TryDecodeBinaryObject(binaryObj);
                if (!string.IsNullOrWhiteSpace(decoded)) return decoded;
            }
        }

        return null;
    }

    private static XElement? FindEmbeddedBinaryObject(XElement docRef)
        => docRef.Elements().FirstOrDefault(e => e.Name.LocalName == "Attachment")
            ?.Elements().FirstOrDefault(e => e.Name.LocalName == "EmbeddedDocumentBinaryObject");

    private static string? TryDecodeAttachment(XElement docRef)
    {
        var binaryObj = FindEmbeddedBinaryObject(docRef);
        return binaryObj is null ? null : TryDecodeBinaryObject(binaryObj);
    }

    private static string? TryDecodeBinaryObject(XElement binaryObj)
    {
        var base64 = binaryObj.Value.Trim();
        if (string.IsNullOrWhiteSpace(base64)) return null;

        var bytes = Convert.FromBase64String(base64);
        return Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
    }

    private static string TransformWithNetXslt(string xmlContent, string xsltContent)
    {
        var xslt = new XslCompiledTransform();
        var readerSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using (var xsltReader = XmlReader.Create(new StringReader(xsltContent), readerSettings))
        {
            xslt.Load(xsltReader, XsltSettings.Default, null);
        }

        using var xmlReader = XmlReader.Create(new StringReader(xmlContent), readerSettings);
        using var sw = new StringWriter();
        using var htmlWriter = XmlWriter.Create(sw, xslt.OutputSettings);
        xslt.Transform(xmlReader, null, htmlWriter, null);
        return sw.ToString();
    }

    private string TransformWithSaxon(string xmlContent, string xsltContent)
    {
        var compiler = packageManager.SaxonProcessor.newXsltCompiler();
        var exec = compiler.compile(xsltContent.AsSource());
        var transformer = exec.load30();

        var docBuilder = packageManager.SaxonProcessor.newDocumentBuilder();
        var inputNode = docBuilder.build(xmlContent.AsSource());

        using var sw = new StringWriter();
        var serializer = packageManager.SaxonProcessor.NewSerializer(sw);
        transformer.setGlobalContextItem(inputNode);
        transformer.applyTemplates(inputNode, serializer);
        return sw.ToString();
    }

    private static string SanitizeHtml(string html)
    {
        var noScripts = ScriptTagRegex().Replace(html, string.Empty);
        return InlineEventRegex().Replace(noScripts, string.Empty);
    }
}
