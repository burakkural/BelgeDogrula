namespace BelgeDogrula.Core.Models;

public sealed class GibPackageInfo
{
    public bool IsLoaded { get; set; }
    public string? LoadError { get; set; }
    public int SchemaCount { get; set; }
    public DateTimeOffset? SchematronLastModifiedUtc { get; set; }
    public DateTimeOffset LoadedAtUtc { get; set; }
    public string? PackageNote { get; set; }
}
