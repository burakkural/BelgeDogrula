namespace BelgeDogrula.Core.Models;

public sealed class DocumentValidationResult
{
    public string FileName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string? RootElementName { get; set; }
    public string? ProfileId { get; set; }
    public string? DocumentId { get; set; }
    public string? Uuid { get; set; }
    public string? IssueDate { get; set; }
    public string? SenderName { get; set; }
    public string? SenderVkn { get; set; }
    public string? ReceiverName { get; set; }
    public string? ReceiverVkn { get; set; }
    public string? PayableAmount { get; set; }
    public string? CurrencyCode { get; set; }

    public bool SchemaExecuted { get; set; }
    public bool SchemaValid { get; set; }
    public List<ValidationIssue> SchemaIssues { get; set; } = [];

    public bool SchematronExecuted { get; set; }
    public bool SchematronValid { get; set; }
    public List<ValidationIssue> SchematronIssues { get; set; } = [];

    public bool SignatureExecuted { get; set; }
    public SignatureValidationResult? SignatureResult { get; set; }

    public string? RawXml { get; set; }
    public string? PreviewHtml { get; set; }
    public string? PreviewXsltSource { get; set; }
}
