namespace BelgeDogrula.Core.Models;

public sealed class ValidationResponse
{
    public string OriginalFileName { get; set; } = string.Empty;
    public bool IsEnvelope { get; set; }
    public string? EnvelopeType { get; set; }
    public EnvelopeInfo? EnvelopeMetadata { get; set; }
    public List<ValidationIssue> EnvelopeSchemaIssues { get; set; } = [];
    public List<ValidationIssue> EnvelopeSchematronIssues { get; set; } = [];
    public List<DocumentValidationResult> Documents { get; set; } = [];
    public long ProcessingTimeMs { get; set; }
}

public sealed class EnvelopeInfo
{
    public string? InstanceIdentifier { get; set; }
    public string? Type { get; set; }
    public string? TypeVersion { get; set; }
    public string? CreationDateAndTime { get; set; }
    public string? SenderIdentifier { get; set; }
    public string? SenderVkn { get; set; }
    public string? ReceiverIdentifier { get; set; }
    public string? ReceiverVkn { get; set; }
    public int ElementCount { get; set; }
}
