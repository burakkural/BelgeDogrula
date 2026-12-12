using BelgeDogrula.Core.Options;
using BelgeDogrula.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BelgeDogrula.Desktop;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.Configure<ValidationOptions>(_ => { });
        services.AddSingleton<GibPackageManager>();
        services.AddSingleton<ITempWorkspaceFactory, TempWorkspaceFactory>();
        services.AddTransient<EnvelopeExtractorService>();
        services.AddTransient<XmlSchemaValidationService>();
        services.AddTransient<SchematronValidationService>();
        services.AddTransient<SignatureValidationService>();
        services.AddTransient<HtmlPreviewService>();
        services.AddTransient<DocumentValidationOrchestrator>();
        services.AddTransient<MainForm>();

        using var provider = services.BuildServiceProvider();

        var opts = provider.GetRequiredService<IOptions<ValidationOptions>>().Value;
        TempWorkspace.SweepOrphans(opts.TempRootPath, TimeSpan.FromMinutes(5));

        var mainForm = provider.GetRequiredService<MainForm>();
        Application.Run(mainForm);
    }
}
