using BelgeDogrula.Core.Options;
using Microsoft.Extensions.Options;

namespace BelgeDogrula.Core.Services;

public interface ITempWorkspaceFactory
{
    TempWorkspace CreateWorkspace();
}

public sealed class TempWorkspaceFactory(IOptions<ValidationOptions> options) : ITempWorkspaceFactory
{
    private readonly string _rootPath = options.Value.TempRootPath;

    public TempWorkspace CreateWorkspace()
    {
        Directory.CreateDirectory(_rootPath);
        var workspacePath = Path.Combine(_rootPath, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspacePath);
        return new TempWorkspace(workspacePath);
    }
}

public sealed class TempWorkspace : IDisposable
{
    public string RootPath { get; }
    private bool _disposed;

    internal TempWorkspace(string rootPath)
    {
        RootPath = rootPath;
    }

    public string GetTempFilePath(string fileName)
    {
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = $"doc_{Guid.NewGuid():N}.xml";
        }

        var candidate = Path.Combine(RootPath, safeName);
        if (!File.Exists(candidate))
        {
            return candidate;
        }

        var stem = Path.GetFileNameWithoutExtension(safeName);
        var ext = Path.GetExtension(safeName);
        return Path.Combine(RootPath, $"{stem}_{Guid.NewGuid():N}{ext}");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        DeleteDirectorySafely(RootPath);
    }

    internal static void DeleteDirectorySafely(string path)
    {
        if (!Directory.Exists(path)) return;

        try
        {
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
                catch
                {
                    // Best-effort attribute reset before deletion
                }
            }

            Directory.Delete(path, recursive: true);
        }
        catch
        {
            // OrphanTempCleanupService will retry if a handle was momentarily held
        }
    }

    public static void SweepOrphans(string rootPath, TimeSpan maxAge)
    {
        if (!Directory.Exists(rootPath)) return;

        var cutoff = DateTime.UtcNow - maxAge;
        foreach (var dir in Directory.EnumerateDirectories(rootPath))
        {
            try
            {
                var info = new DirectoryInfo(dir);
                if (info.CreationTimeUtc < cutoff)
                {
                    DeleteDirectorySafely(dir);
                }
            }
            catch
            {
                // Ignore individual directory failures
            }
        }
    }
}
