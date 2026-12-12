using BelgeDogrula.Core.Options;
using BelgeDogrula.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BelgeDogrula.Tests;

public sealed class ValidationTestFixture : IDisposable
{
    public string TempRoot { get; }
    public GibPackageManager PackageManager { get; }
    public ITempWorkspaceFactory WorkspaceFactory { get; }
    public EnvelopeExtractorService EnvelopeExtractor { get; }
    public XmlSchemaValidationService SchemaValidator { get; }
    public SchematronValidationService SchematronValidator { get; }
    public SignatureValidationService SignatureValidator { get; }
    public HtmlPreviewService HtmlPreview { get; }
    public DocumentValidationOrchestrator Orchestrator { get; }

    public ValidationTestFixture()
    {
        TempRoot = Path.Combine(Path.GetTempPath(), "BelgeDogrula_Tests_" + Guid.NewGuid().ToString("N"));
        var gibPath = Path.Combine(AppContext.BaseDirectory, "GibPackage");

        var options = Microsoft.Extensions.Options.Options.Create(new ValidationOptions
        {
            GibPackagePath = gibPath,
            TempRootPath = TempRoot
        });

        PackageManager = new GibPackageManager(options, NullLogger<GibPackageManager>.Instance);
        WorkspaceFactory = new TempWorkspaceFactory(options);
        EnvelopeExtractor = new EnvelopeExtractorService(options);
        SchemaValidator = new XmlSchemaValidationService(PackageManager);
        SchematronValidator = new SchematronValidationService(PackageManager);
        SignatureValidator = new SignatureValidationService();
        HtmlPreview = new HtmlPreviewService(PackageManager);
        Orchestrator = new DocumentValidationOrchestrator(
            WorkspaceFactory,
            EnvelopeExtractor,
            SchemaValidator,
            SchematronValidator,
            SignatureValidator,
            HtmlPreview);
    }

    public static string ReadTestData(string fileName)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", fileName));

    public void Dispose()
    {
        PackageManager.Dispose();
        if (Directory.Exists(TempRoot))
        {
            Directory.Delete(TempRoot, recursive: true);
        }
    }
}
