namespace BelgeDogrula.Core.Models;

public sealed class ValidationIssue
{
    public string Source { get; set; } = string.Empty; // "Schema" | "Schematron"
    public string Severity { get; set; } = "Error"; // "Error" | "Warning"
    public string? RuleId { get; set; }
    public string? Test { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? XPath { get; set; }
    public int? LineNumber { get; set; }
    public int? ColumnNumber { get; set; }
}
