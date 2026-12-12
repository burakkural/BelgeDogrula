namespace BelgeDogrula.Core.Options;

public sealed class ValidationOptions
{
    public const string SectionName = "Validation";

    public long MaxUploadSizeBytes { get; set; } = 50 * 1024 * 1024; // 50 MB
    public long MaxUncompressedZipBytes { get; set; } = 150 * 1024 * 1024; // 150 MB
    public int MaxZipEntries { get; set; } = 100;
    public string GibPackagePath { get; set; } = "GibPackage";
    public string TempRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "BelgeDogrula");
}
