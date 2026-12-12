using System.Xml;
using System.Xml.Schema;
using BelgeDogrula.Core.Models;

namespace BelgeDogrula.Core.Services;

public sealed class XmlSchemaValidationService(GibPackageManager packageManager)
{
    public List<ValidationIssue> Validate(string xmlContent, string? rootNamespace)
    {
        var issues = new List<ValidationIssue>();
        var schemaSet = packageManager.GetSchemaSet(rootNamespace);

        if (schemaSet is null)
        {
            issues.Add(new ValidationIssue
            {
                Source = "Schema",
                Severity = "Error",
                RuleId = "XSD-NOT-FOUND",
                Message = $"Bu belge namespace'i için yüklü XSD şeması bulunamadı: '{rootNamespace ?? "(boş)"}'."
            });
            return issues;
        }

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            ValidationType = ValidationType.Schema,
            Schemas = schemaSet,
            ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints |
                              XmlSchemaValidationFlags.ReportValidationWarnings
        };

        settings.ValidationEventHandler += (_, args) =>
        {
            issues.Add(new ValidationIssue
            {
                Source = "Schema",
                Severity = args.Severity == XmlSeverityType.Warning ? "Warning" : "Error",
                Message = args.Message,
                LineNumber = args.Exception?.LineNumber > 0 ? args.Exception.LineNumber : null,
                ColumnNumber = args.Exception?.LinePosition > 0 ? args.Exception.LinePosition : null
            });
        };

        try
        {
            using var sr = new StringReader(xmlContent);
            using var reader = XmlReader.Create(sr, settings);
            while (reader.Read())
            {
                // Stream through entire document to trigger validation events
            }
        }
        catch (XmlException ex)
        {
            issues.Add(new ValidationIssue
            {
                Source = "Schema",
                Severity = "Error",
                RuleId = "XML-SYNTAX",
                Message = ex.Message,
                LineNumber = ex.LineNumber > 0 ? ex.LineNumber : null,
                ColumnNumber = ex.LinePosition > 0 ? ex.LinePosition : null
            });
        }

        return issues;
    }
}
