namespace BelgeDogrula.Core.Models;

public sealed class SignatureValidationResult
{
    public bool HasSignature { get; set; }
    public bool IsCryptographicallyValid { get; set; }
    public bool IsXadesValid { get; set; }
    public bool IsCertificateTimeValid { get; set; }
    public bool IsChainValid { get; set; }
    public string? SignatureMethod { get; set; }
    public string? SigningTime { get; set; }
    public CertificateInfo? Certificate { get; set; }
    public List<string> Checks { get; set; } = [];
    public List<string> Errors { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
}

public sealed class CertificateInfo
{
    public string? SubjectName { get; set; }
    public string? CommonName { get; set; }
    public string? SerialOrTaxId { get; set; }
    public string? Organization { get; set; }
    public string? IssuerName { get; set; }
    public DateTimeOffset NotBefore { get; set; }
    public DateTimeOffset NotAfter { get; set; }
    public string? Thumbprint { get; set; }
    public string? SerialNumber { get; set; }
}
