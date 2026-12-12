using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using BelgeDogrula.Core.Models;
using BelgeDogrula.Core.Options;
using Microsoft.Extensions.Options;

namespace BelgeDogrula.Core.Services;

public sealed class ExtractedDocument
{
    public string FileName { get; init; } = string.Empty;
    public string FilePath { get; init; } = string.Empty;
    public string XmlContent { get; init; } = string.Empty;
}

public sealed class ExtractionResult
{
    public bool IsEnvelope { get; init; }
    public string? EnvelopeType { get; init; }
    public string? EnvelopeXmlPath { get; init; }
    public string? EnvelopeXmlContent { get; init; }
    public EnvelopeInfo? EnvelopeMetadata { get; init; }
    public List<ExtractedDocument> Documents { get; init; } = [];
}

public sealed class EnvelopeExtractorService(IOptions<ValidationOptions> options)
{
    private const string SbdhNamespace = "http://www.unece.org/cefact/namespaces/StandardBusinessDocumentHeader";
    private readonly ValidationOptions _options = options.Value;

    public async Task<ExtractionResult> ExtractAsync(
        string uploadedFilePath,
        string originalFileName,
        TempWorkspace workspace,
        CancellationToken cancellationToken = default)
    {
        var isZip = IsZipFile(uploadedFilePath, originalFileName);
        if (isZip)
        {
            return await ExtractZipAsync(uploadedFilePath, workspace, cancellationToken);
        }

        var xmlContent = await File.ReadAllTextAsync(uploadedFilePath, Encoding.UTF8, cancellationToken);
        var doc = ParseSecureXml(xmlContent);

        if (doc.Root?.Name.LocalName == "StandardBusinessDocument" &&
            doc.Root.Name.NamespaceName == SbdhNamespace)
        {
            return await ExtractSbdhEnvelopeAsync(doc, uploadedFilePath, xmlContent, workspace, cancellationToken);
        }

        return new ExtractionResult
        {
            IsEnvelope = false,
            Documents =
            [
                new ExtractedDocument
                {
                    FileName = Path.GetFileName(originalFileName),
                    FilePath = uploadedFilePath,
                    XmlContent = xmlContent
                }
            ]
        };
    }

    private async Task<ExtractionResult> ExtractZipAsync(
        string zipPath,
        TempWorkspace workspace,
        CancellationToken cancellationToken)
    {
        var extractedDocs = new List<ExtractedDocument>();
        EnvelopeInfo? sbdhMetadata = null;
        string? envelopeXmlPath = null;
        string? envelopeXmlContent = null;
        string? envelopeType = "ZIP Arşivi";

        long totalUncompressed = 0;
        int entryCount = 0;

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(entry.Name)) continue; // directory

            entryCount++;
            if (entryCount > _options.MaxZipEntries)
            {
                throw new InvalidOperationException($"ZIP arşivi en fazla {_options.MaxZipEntries} dosya içerebilir.");
            }

            if (entry.Length > _options.MaxUploadSizeBytes)
            {
                throw new InvalidOperationException($"ZIP içindeki '{entry.Name}' dosyası 50 MB sınırını aşıyor.");
            }

            if (!entry.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var targetPath = workspace.GetTempFilePath(entry.Name);
            var fullTarget = Path.GetFullPath(targetPath);
            var fullRoot = Path.GetFullPath(workspace.RootPath);
            if (!fullTarget.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Geçersiz arşiv dosya yolu tespit edildi.");
            }

            await using (var entryStream = entry.Open())
            await using (var outStream = File.Create(targetPath))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await entryStream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    totalUncompressed += read;
                    if (totalUncompressed > _options.MaxUncompressedZipBytes)
                    {
                        throw new InvalidOperationException("ZIP arşivi açılmış toplam boyut sınırını (150 MB) aşıyor.");
                    }

                    await outStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }

            var xmlContent = await File.ReadAllTextAsync(targetPath, Encoding.UTF8, cancellationToken);
            var doc = ParseSecureXml(xmlContent);

            if (doc.Root?.Name.LocalName == "StandardBusinessDocument" &&
                doc.Root.Name.NamespaceName == SbdhNamespace)
            {
                var sbdhResult = await ExtractSbdhEnvelopeAsync(doc, targetPath, xmlContent, workspace, cancellationToken);
                sbdhMetadata ??= sbdhResult.EnvelopeMetadata;
                envelopeXmlPath ??= sbdhResult.EnvelopeXmlPath;
                envelopeXmlContent ??= sbdhResult.EnvelopeXmlContent;
                envelopeType = "ZIP + SBDH Zarfı";
                extractedDocs.AddRange(sbdhResult.Documents);
            }
            else
            {
                extractedDocs.Add(new ExtractedDocument
                {
                    FileName = Path.GetFileName(entry.Name),
                    FilePath = targetPath,
                    XmlContent = xmlContent
                });
            }
        }

        if (extractedDocs.Count == 0)
        {
            throw new InvalidOperationException("ZIP arşivi içinde doğrulanabilir XML belgesi bulunamadı.");
        }

        return new ExtractionResult
        {
            IsEnvelope = true,
            EnvelopeType = envelopeType,
            EnvelopeXmlPath = envelopeXmlPath,
            EnvelopeXmlContent = envelopeXmlContent,
            EnvelopeMetadata = sbdhMetadata,
            Documents = extractedDocs
        };
    }

    private static async Task<ExtractionResult> ExtractSbdhEnvelopeAsync(
        XDocument doc,
        string envelopePath,
        string envelopeXmlContent,
        TempWorkspace workspace,
        CancellationToken cancellationToken)
    {
        var root = doc.Root!;
        XNamespace sh = SbdhNamespace;
        var header = root.Element(sh + "StandardBusinessDocumentHeader");
        var docId = header?.Element(sh + "DocumentIdentification");
        var sender = header?.Element(sh + "Sender");
        var receiver = header?.Element(sh + "Receiver");

        var rootNamespaces = root.Attributes()
            .Where(a => a.IsNamespaceDeclaration)
            .ToList();

        var elementLists = root.Descendants()
            .Where(e => e.Name.LocalName == "ElementList")
            .ToList();

        var extractedDocs = new List<ExtractedDocument>();
        var idx = 0;

        foreach (var list in elementLists)
        {
            foreach (var child in list.Elements())
            {
                cancellationToken.ThrowIfCancellationRequested();
                idx++;

                var cloned = new XElement(child);
                foreach (var nsAttr in rootNamespaces)
                {
                    if (cloned.Attribute(nsAttr.Name) is null)
                    {
                        cloned.Add(new XAttribute(nsAttr));
                    }
                }

                var ublId = cloned.Elements()
                    .FirstOrDefault(e => e.Name.LocalName == "ID")?.Value?.Trim();
                var safeId = string.IsNullOrWhiteSpace(ublId)
                    ? $"{cloned.Name.LocalName}_{idx}"
                    : SanitizeFileName(ublId);
                var fileName = $"{safeId}.xml";
                var outPath = workspace.GetTempFilePath(fileName);

                var sb = new StringBuilder();
                var settings = new XmlWriterSettings
                {
                    Async = true,
                    Indent = false,
                    OmitXmlDeclaration = false,
                    Encoding = new UTF8Encoding(false)
                };
                await using (var writer = XmlWriter.Create(outPath, settings))
                {
                    cloned.WriteTo(writer);
                }

                var extractedXml = await File.ReadAllTextAsync(outPath, Encoding.UTF8, cancellationToken);
                extractedDocs.Add(new ExtractedDocument
                {
                    FileName = Path.GetFileName(outPath),
                    FilePath = outPath,
                    XmlContent = extractedXml
                });
            }
        }

        var metadata = new EnvelopeInfo
        {
            InstanceIdentifier = docId?.Element(sh + "InstanceIdentifier")?.Value,
            Type = docId?.Element(sh + "Type")?.Value,
            TypeVersion = docId?.Element(sh + "TypeVersion")?.Value,
            CreationDateAndTime = docId?.Element(sh + "CreationDateAndTime")?.Value,
            SenderIdentifier = sender?.Element(sh + "Identifier")?.Value,
            SenderVkn = sender?.Elements(sh + "ContactInformation")
                .FirstOrDefault(c => c.Element(sh + "ContactTypeIdentifier")?.Value == "VKN_TCKN")
                ?.Element(sh + "Contact")?.Value,
            ReceiverIdentifier = receiver?.Element(sh + "Identifier")?.Value,
            ReceiverVkn = receiver?.Elements(sh + "ContactInformation")
                .FirstOrDefault(c => c.Element(sh + "ContactTypeIdentifier")?.Value == "VKN_TCKN")
                ?.Element(sh + "Contact")?.Value,
            ElementCount = extractedDocs.Count
        };

        return new ExtractionResult
        {
            IsEnvelope = true,
            EnvelopeType = $"SBDH Zarf ({metadata.Type ?? "Belirsiz"})",
            EnvelopeXmlPath = envelopePath,
            EnvelopeXmlContent = envelopeXmlContent,
            EnvelopeMetadata = metadata,
            Documents = extractedDocs
        };
    }

    public static XDocument ParseSecureXml(string xmlContent)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 1024,
            MaxCharactersInDocument = 60_000_000
        };

        using var sr = new StringReader(xmlContent);
        using var reader = XmlReader.Create(sr, settings);
        return XDocument.Load(reader, LoadOptions.SetLineInfo);
    }

    private static bool IsZipFile(string filePath, string originalFileName)
    {
        if (originalFileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        Span<byte> header = stackalloc byte[4];
        using var fs = File.OpenRead(filePath);
        return fs.Read(header) == 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04;
    }

    private static string SanitizeFileName(string input)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(input.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return cleaned.Length > 64 ? cleaned[..64] : cleaned;
    }
}
