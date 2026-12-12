using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using BelgeDogrula.Core.Models;
using net.liberty_development.SaxonHE12s9apiExtensions;
using net.sf.saxon.s9api;

namespace BelgeDogrula.Core.Services;

public sealed partial class SchematronValidationService(GibPackageManager packageManager)
{
    private const string SvrlNamespace = "http://purl.oclc.org/dsdl/svrl";

    [GeneratedRegex(@"^(?:Q\{(?<qns>[^}]*)\}|(?:\*:)?)(?<name>[A-Za-z0-9_\-\.]+)(?:\[namespace-uri\(\)='(?<ns>[^']*)'\])?(?:\[(?<idx>\d+)\])?$", RegexOptions.Compiled)]
    private static partial Regex StepRegex();

    public List<ValidationIssue> Validate(string xmlContent, string? profileId)
    {
        var executable = packageManager.GetSchematronExecutable();
        if (executable is null)
        {
            return
            [
                new ValidationIssue
                {
                    Source = "Schematron",
                    Severity = "Error",
                    RuleId = "SCH-NOT-LOADED",
                    Message = "Şematron kuralları henüz yüklenemedi."
                }
            ];
        }

        // Parse securely first (prohibit DTD/XXE) and retain line info for XPath -> Line mapping
        var xDoc = EnvelopeExtractorService.ParseSecureXml(xmlContent);

        var transformer = executable.load30();
        if (string.Equals(profileId, "EARSIVFATURA", StringComparison.OrdinalIgnoreCase))
        {
            var parameters = new java.util.HashMap();
            parameters.put(new QName("type"), new XdmAtomicValue("earchive"));
            transformer.setStylesheetParameters(parameters);
        }

        var docBuilder = packageManager.SaxonProcessor.newDocumentBuilder();
        var inputNode = docBuilder.build(xmlContent.AsSource());

        var svrlDestination = new XdmDestination();
        transformer.setGlobalContextItem(inputNode);
        transformer.applyTemplates(inputNode, svrlDestination);

        var svrlXml = XDocument.Parse(svrlDestination.getXdmNode().toString());
        XNamespace svrl = SvrlNamespace;

        var issues = new List<ValidationIssue>();
        foreach (var elem in svrlXml.Descendants())
        {
            if (elem.Name != svrl + "failed-assert" && elem.Name != svrl + "successful-report")
            {
                continue;
            }

            var isWarning = elem.Name == svrl + "successful-report";
            var location = elem.Attribute("location")?.Value;
            var test = elem.Attribute("test")?.Value;
            var ruleId = elem.Attribute("id")?.Value;
            var message = elem.Element(svrl + "text")?.Value?.Trim() ?? "Şematron kural ihlali.";

            var (line, col) = ResolveLineNumber(xDoc, location);

            issues.Add(new ValidationIssue
            {
                Source = "Schematron",
                Severity = isWarning ? "Warning" : "Error",
                RuleId = ruleId,
                Test = test,
                Message = message,
                XPath = location,
                LineNumber = line,
                ColumnNumber = col
            });
        }

        return issues;
    }

    private static (int? Line, int? Column) ResolveLineNumber(XDocument doc, string? svrlLocation)
    {
        if (string.IsNullOrWhiteSpace(svrlLocation) || doc.Root is null)
        {
            return (null, null);
        }

        var segments = svrlLocation.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0) return (null, null);

        XElement? current = null;
        for (int i = 0; i < segments.Length; i++)
        {
            var match = StepRegex().Match(segments[i]);
            if (!match.Success) break;

            var name = match.Groups["name"].Value;
            var ns = match.Groups["qns"].Success
                ? match.Groups["qns"].Value
                : match.Groups["ns"].Success
                    ? match.Groups["ns"].Value
                    : null;
            var idx = match.Groups["idx"].Success ? int.Parse(match.Groups["idx"].Value) : 1;

            if (i == 0)
            {
                if (doc.Root.Name.LocalName == name && (ns is null || doc.Root.Name.NamespaceName == ns))
                {
                    current = doc.Root;
                }
                else
                {
                    break;
                }
            }
            else if (current is not null)
            {
                current = current.Elements()
                    .Where(e => e.Name.LocalName == name && (ns is null || e.Name.NamespaceName == ns))
                    .Skip(idx - 1)
                    .FirstOrDefault();
            }

            if (current is null) break;
        }

        if (current is IXmlLineInfo lineInfo && lineInfo.HasLineInfo())
        {
            return (lineInfo.LineNumber, lineInfo.LinePosition);
        }

        return (null, null);
    }
}
