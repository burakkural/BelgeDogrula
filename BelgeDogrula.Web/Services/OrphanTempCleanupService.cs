using BelgeDogrula.Core.Options;
using BelgeDogrula.Core.Services;
using Microsoft.Extensions.Options;

namespace BelgeDogrula.Web.Services;

public sealed class OrphanTempCleanupService(
    IOptions<ValidationOptions> options,
    ILogger<OrphanTempCleanupService> logger) : BackgroundService
{
    private readonly string _rootPath = options.Value.TempRootPath;
    private static readonly TimeSpan OrphanAgeThreshold = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        SweepOrphans();

        using var timer = new PeriodicTimer(SweepInterval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }

                SweepOrphans();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Geçici dizin temizliği sırasında hata oluştu.");
            }
        }
    }

    private void SweepOrphans()
    {
        TempWorkspace.SweepOrphans(_rootPath, OrphanAgeThreshold);
    }
}
