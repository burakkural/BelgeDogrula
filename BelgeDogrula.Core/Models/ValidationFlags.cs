namespace BelgeDogrula.Core.Models;

public sealed class ValidationFlags
{
    public bool RunSchema { get; set; } = true;
    public bool RunSchematron { get; set; } = true;
    public bool RunSignature { get; set; } = true;
    public bool GeneratePreview { get; set; } = true;
}
