using System.Xml;
using System.Xml.Schema;
using BelgeDogrula.Core.Models;
using BelgeDogrula.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using net.liberty_development.SaxonHE12s9apiExtensions;
using net.sf.saxon.s9api;

namespace BelgeDogrula.Core.Services;

public sealed class GibPackageManager : IDisposable
{
    private readonly string _packageRoot;
    private readonly ILogger<GibPackageManager> _logger;
    private readonly FileSystemWatcher? _watcher;
    private readonly object _reloadLock = new();
    private Timer? _debounceTimer;
    private volatile PackageSnapshot _snapshot = new();

    public Processor SaxonProcessor { get; } = new(false);

    public GibPackageManager(
        IOptions<ValidationOptions> options,
        ILogger<GibPackageManager> logger)
    {
        _logger = logger;
        var configuredPath = options.Value.GibPackagePath;
        _packageRoot = ResolvePackagePath(configuredPath);

        LoadPackage();

        if (Directory.Exists(_packageRoot))
        {
            _watcher = new FileSystemWatcher(_packageRoot)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime
            };
            _watcher.Changed += OnPackageChanged;
            _watcher.Created += OnPackageChanged;
            _watcher.Deleted += OnPackageChanged;
            _watcher.Renamed += OnPackageChanged;
            _watcher.EnableRaisingEvents = true;
        }
    }

    public GibPackageInfo GetPackageInfo()
    {
        var snap = _snapshot;
        return new GibPackageInfo
        {
            IsLoaded = snap.IsLoaded,
            LoadError = snap.LoadError,
            SchemaCount = snap.SchemaSetsByNamespace.Count,
            SchematronLastModifiedUtc = snap.SchematronLastModifiedUtc,
            LoadedAtUtc = snap.LoadedAtUtc,
            PackageNote = snap.PackageNote
        };
    }

    public XmlSchemaSet? GetSchemaSet(string? targetNamespace)
    {
        if (string.IsNullOrWhiteSpace(targetNamespace)) return null;
        return _snapshot.SchemaSetsByNamespace.TryGetValue(targetNamespace, out var set) ? set : null;
    }

    public XsltExecutable? GetSchematronExecutable() => _snapshot.SchematronExecutable;

    public string? GetFallbackXsltPath(string? rootLocalName)
    {
        var xsltDir = Path.Combine(_packageRoot, "xslt");
        if (!Directory.Exists(xsltDir)) return null;

        var fileName = rootLocalName switch
        {
            "DespatchAdvice" => "irsaliye.xslt",
            "ReceiptAdvice" => "irsaliyeyaniti.xslt",
            "ApplicationResponse" => "appResponse.xslt",
            _ => "general.xslt"
        };

        var fullPath = Path.Combine(xsltDir, fileName);
        return File.Exists(fullPath) ? fullPath : null;
    }

    private void OnPackageChanged(object sender, FileSystemEventArgs e)
    {
        lock (_reloadLock)
        {
            _debounceTimer?.Dispose();
            _debounceTimer = new Timer(_ => LoadPackage(), null, TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);
        }
    }

    public void LoadPackage()
    {
        lock (_reloadLock)
        {
            try
            {
                var schemas = LoadSchemaSets();
                var (schematronExec, schModUtc, note) = CompileSchematron();

                _snapshot = new PackageSnapshot
                {
                    IsLoaded = true,
                    SchemaSetsByNamespace = schemas,
                    SchematronExecutable = schematronExec,
                    SchematronLastModifiedUtc = schModUtc,
                    LoadedAtUtc = DateTimeOffset.UtcNow,
                    PackageNote = note
                };

                _logger.LogInformation(
                    "GİB paketi yüklendi. Şema sayısı: {Count}, Şematron tarihi: {Date}",
                    schemas.Count,
                    schModUtc);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GİB paketi yüklenirken hata oluştu.");
                _snapshot = new PackageSnapshot
                {
                    IsLoaded = false,
                    LoadError = ex.Message,
                    LoadedAtUtc = DateTimeOffset.UtcNow
                };
            }
        }
    }

    private Dictionary<string, XmlSchemaSet> LoadSchemaSets()
    {
        var result = new Dictionary<string, XmlSchemaSet>(StringComparer.Ordinal);
        var xsdDir = Path.Combine(_packageRoot, "xsd");

        var maindocDir = Path.Combine(xsdDir, "maindoc");
        if (Directory.Exists(maindocDir))
        {
            foreach (var xsdFile in Directory.EnumerateFiles(maindocDir, "*.xsd"))
            {
                var set = CompileSingleEntrySchema(xsdFile, xsdDir);
                foreach (XmlSchema schema in set.Schemas())
                {
                    if (!string.IsNullOrWhiteSpace(schema.TargetNamespace) &&
                        schema.SourceUri?.EndsWith(Path.GetFileName(xsdFile), StringComparison.OrdinalIgnoreCase) == true)
                    {
                        result[schema.TargetNamespace] = set;
                    }
                }
            }
        }

        // Envelope schema (StandardBusinessDocument)
        var sbdhXsd = Path.Combine(xsdDir, "Envelope", "PackageProxy_1_2.xsd");
        if (!File.Exists(sbdhXsd))
        {
            sbdhXsd = Path.Combine(xsdDir, "Envelope", "StandardBusinessDocumentHeader.xsd");
        }

        if (File.Exists(sbdhXsd))
        {
            var envSet = new XmlSchemaSet { XmlResolver = new LocalXsdResolver(xsdDir) };
            var xmldsigXsd = Path.Combine(xsdDir, "common", "UBL-xmldsig-core-schema-2.1.xsd");
            if (File.Exists(xmldsigXsd))
            {
                AddSchemaFile(envSet, xmldsigXsd, xsdDir);
            }

            AddSchemaFile(envSet, sbdhXsd, xsdDir);
            var sbdhAlt = Path.Combine(xsdDir, "Envelope", "StandardBusinessDocumentHeader.xsd");
            if (File.Exists(sbdhAlt) && !string.Equals(sbdhXsd, sbdhAlt, StringComparison.OrdinalIgnoreCase))
            {
                AddSchemaFile(envSet, sbdhAlt, xsdDir);
            }

            envSet.Compile();
            result["http://www.unece.org/cefact/namespaces/StandardBusinessDocumentHeader"] = envSet;
        }

        return result;
    }

    private static XmlSchemaSet CompileSingleEntrySchema(string xsdPath, string xsdRootDir)
    {
        var set = new XmlSchemaSet
        {
            XmlResolver = new LocalXsdResolver(xsdRootDir)
        };
        AddSchemaFile(set, xsdPath, xsdRootDir);
        set.Compile();
        return set;
    }

    private static void AddSchemaFile(XmlSchemaSet set, string xsdPath, string xsdRootDir)
    {
        var settings = new XmlReaderSettings
        {
            // GİB's UBL-xmldsig-core-schema-2.1.xsd declares internal DTD entities (e.g. &dsig;)
            DtdProcessing = DtdProcessing.Parse,
            XmlResolver = new LocalXsdResolver(xsdRootDir)
        };
        using var reader = XmlReader.Create(xsdPath, settings);
        set.Add(null, reader);
    }

    private sealed class LocalXsdResolver(string xsdRootDir) : XmlUrlResolver
    {
        public override Uri ResolveUri(Uri? baseUri, string? relativeUri)
        {
            var resolved = base.ResolveUri(baseUri, relativeUri);
            if (resolved.IsFile && File.Exists(resolved.LocalPath))
            {
                return resolved;
            }

            if (!string.IsNullOrWhiteSpace(relativeUri))
            {
                var fileName = Path.GetFileName(relativeUri);
                foreach (var sub in new[] { "maindoc", "common", "Envelope", "HRXML" })
                {
                    var candidate = Path.Combine(xsdRootDir, sub, fileName);
                    if (File.Exists(candidate))
                    {
                        return new Uri(candidate);
                    }
                }
            }

            return resolved;
        }
    }

    private (XsltExecutable? Executable, DateTimeOffset? LastModifiedUtc, string? Note) CompileSchematron()
    {
        var schPath = Path.Combine(_packageRoot, "schematron", "UBL-TR_Main_Schematron.xml");
        var pipelinePath = Path.Combine(_packageRoot, "iso-schematron", "pipeline-for-svrl.xsl");

        if (!File.Exists(schPath) || !File.Exists(pipelinePath))
        {
            throw new FileNotFoundException("Şematron veya SchXslt pipeline dosyası bulunamadı.");
        }

        var schInfo = new FileInfo(schPath);
        string? note = null;
        var historyPath = Path.Combine(_packageRoot, "schematron", "History.txt");
        if (File.Exists(historyPath))
        {
            note = File.ReadLines(historyPath).FirstOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim();
        }

        var compiler = SaxonProcessor.newXsltCompiler();
        var pipelineExec = compiler.Compile(new FileInfo(pipelinePath));

        // Step 1: Compile UBL-TR_Main_Schematron.xml -> intermediate XSLT 2.0 stylesheet
        var transformer = pipelineExec.load30();
        var compileParams = new java.util.HashMap();
        compileParams.put(new QName("schxslt.compile.default-query-binding"), new XdmAtomicValue("xslt2"));
        transformer.setStylesheetParameters(compileParams);

        var docBuilder = SaxonProcessor.newDocumentBuilder();
        var schText = File.ReadAllText(schPath)
            .Replace("<let name=\"type\" value=\"efatura\"/>", "<let name=\"type\" value=\"'efatura'\"/>");
        var schNode = docBuilder.build(schText.AsSource(new Uri(schPath).AbsoluteUri));

        var compiledXsltDom = new XdmDestination();
        transformer.applyTemplates(schNode, compiledXsltDom);

        // Convert top-level $type variable to an xsl:param so caller can override with 'earchive'
        var compiledXsltText = compiledXsltDom.getXdmNode().toString();
        compiledXsltText = System.Text.RegularExpressions.Regex.Replace(
            compiledXsltText,
            @"<xsl:variable\b([^>]*\bname=""type""[^>]*?)/>",
            "<xsl:param$1/>");
        compiledXsltText = System.Text.RegularExpressions.Regex.Replace(
            compiledXsltText,
            @"<xsl:variable\b([^>]*\bname=""type""[^>]*)>\s*</xsl:variable>",
            "<xsl:param$1/>");

        // Step 2: Compile the generated XSLT 2.0 stylesheet into XsltExecutable
        var validatorCompiler = SaxonProcessor.newXsltCompiler();
        var exec = validatorCompiler.compile(compiledXsltText.AsSource(new Uri(schPath).AbsoluteUri));

        return (exec, new DateTimeOffset(schInfo.LastWriteTimeUtc, TimeSpan.Zero), note);
    }

    private static string ResolvePackagePath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
        {
            return configuredPath;
        }

        var baseCandidate = Path.Combine(AppContext.BaseDirectory, configuredPath);
        if (Directory.Exists(baseCandidate))
        {
            return baseCandidate;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), configuredPath);
    }

    public void Dispose()
    {
        _watcher?.Dispose();
        _debounceTimer?.Dispose();
    }

    private sealed class PackageSnapshot
    {
        public bool IsLoaded { get; init; }
        public string? LoadError { get; init; }
        public Dictionary<string, XmlSchemaSet> SchemaSetsByNamespace { get; init; } = [];
        public XsltExecutable? SchematronExecutable { get; init; }
        public DateTimeOffset? SchematronLastModifiedUtc { get; init; }
        public DateTimeOffset LoadedAtUtc { get; init; }
        public string? PackageNote { get; init; }
    }
}
