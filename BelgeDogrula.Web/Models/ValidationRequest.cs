using BelgeDogrula.Core.Models;
using Microsoft.AspNetCore.Http;

namespace BelgeDogrula.Web.Models;

public sealed class ValidationRequest
{
    public IFormFile? File { get; set; }
    public bool RunSchema { get; set; } = true;
    public bool RunSchematron { get; set; } = true;
    public bool RunSignature { get; set; } = true;
    public bool GeneratePreview { get; set; } = true;

    public ValidationFlags ToFlags() => new()
    {
        RunSchema = RunSchema,
        RunSchematron = RunSchematron,
        RunSignature = RunSignature,
        GeneratePreview = GeneratePreview
    };
}
