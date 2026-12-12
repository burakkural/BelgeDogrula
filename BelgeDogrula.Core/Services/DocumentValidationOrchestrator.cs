using System.Diagnostics;
using System.Xml.Linq;
using BelgeDogrula.Core.Models;

namespace BelgeDogrula.Core.Services;

public sealed class DocumentValidationOrchestrator(
    ITempWorkspaceFactory workspaceFactory,
    EnvelopeExtractorService envelopeExtractor,
    XmlSchemaValidationService schemaValidator,
    SchematronValidationService schematronValidator,
    SignatureValidationService signatureValidator,
    HtmlPreviewService htmlPreviewService)
{
    public async Task<ValidationResponse> ValidateAsync(
        Stream fileStream,
        string originalFileName,
        ValidationFlags options,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        using var workspace = workspaceFactory.CreateWorkspace();
        var uploadedTempPath = workspace.GetTempFilePath(originalFileName);

        await using (var fs = File.Create(uploadedTempPath))
        {
            await fileStream.CopyToAsync(fs, cancellationToken);
        }

        var extraction = await envelopeExtractor.ExtractAsync(
            uploadedTempPath,
            originalFileName,
            workspace,
            cancellationToken);

        var response = new ValidationResponse
        {
            OriginalFileName = Path.GetFileName(originalFileName),
            IsEnvelope = extraction.IsEnvelope,
            EnvelopeType = extraction.EnvelopeType,
            EnvelopeMetadata = extraction.EnvelopeMetadata
        };

        if (extraction.IsEnvelope && !string.IsNullOrWhiteSpace(extraction.EnvelopeXmlContent))
        {
            if (options.RunSchema)
            {
                response.EnvelopeSchemaIssues = schemaValidator.Validate(
                    extraction.EnvelopeXmlContent,
                    "http://www.unece.org/cefact/namespaces/StandardBusinessDocumentHeader");
            }

            if (options.RunSchematron)
            {
                response.EnvelopeSchematronIssues = schematronValidator.Validate(
                    extraction.EnvelopeXmlContent,
                    null);
            }
        }

        foreach (var doc in extraction.Documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var docResult = ValidateSingleDocument(doc, options);
            response.Documents.Add(docResult);
        }

        sw.Stop();
        response.ProcessingTimeMs = sw.ElapsedMilliseconds;
        return response;
    }

    private DocumentValidationResult ValidateSingleDocument(ExtractedDocument doc, ValidationFlags options)
    {
        var xDoc = EnvelopeExtractorService.ParseSecureXml(doc.XmlContent);
        var root = xDoc.Root;
        var rootLocalName = root?.Name.LocalName;
        var rootNamespace = root?.Name.NamespaceName;

        var profileId = FindFirstValue(root, "ProfileID");
        var docType = MapDocumentType(rootLocalName, profileId);

        var result = new DocumentValidationResult
        {
            FileName = doc.FileName,
            DocumentType = docType,
            RootElementName = rootLocalName,
            ProfileId = profileId,
            DocumentId = FindFirstValue(root, "ID"),
            Uuid = FindFirstValue(root, "UUID"),
            IssueDate = FindFirstValue(root, "IssueDate"),
            SenderName = FindPartyName(root, "AccountingSupplierParty") ?? FindPartyName(root, "DespatchSupplierParty") ?? FindPartyName(root, "SenderParty"),
            SenderVkn = FindPartyId(root, "AccountingSupplierParty") ?? FindPartyId(root, "DespatchSupplierParty") ?? FindPartyId(root, "SenderParty"),
            ReceiverName = FindPartyName(root, "AccountingCustomerParty") ?? FindPartyName(root, "DeliveryCustomerParty") ?? FindPartyName(root, "ReceiverParty"),
            ReceiverVkn = FindPartyId(root, "AccountingCustomerParty") ?? FindPartyId(root, "DeliveryCustomerParty") ?? FindPartyId(root, "ReceiverParty"),
            PayableAmount = root?.Elements().FirstOrDefault(e => e.Name.LocalName == "LegalMonetaryTotal")
                ?.Elements().FirstOrDefault(e => e.Name.LocalName == "PayableAmount")?.Value,
            CurrencyCode = FindFirstValue(root, "DocumentCurrencyCode"),
            RawXml = doc.XmlContent
        };

        if (options.RunSchema)
        {
            result.SchemaExecuted = true;
            result.SchemaIssues = schemaValidator.Validate(doc.XmlContent, rootNamespace);
            result.SchemaValid = result.SchemaIssues.All(i => !string.Equals(i.Severity, "Error", StringComparison.OrdinalIgnoreCase));
        }

        if (options.RunSchematron)
        {
            result.SchematronExecuted = true;
            result.SchematronIssues = schematronValidator.Validate(doc.XmlContent, profileId);
            result.SchematronValid = result.SchematronIssues.All(i => !string.Equals(i.Severity, "Error", StringComparison.OrdinalIgnoreCase));
        }

        if (options.RunSignature)
        {
            result.SignatureExecuted = true;
            result.SignatureResult = signatureValidator.Validate(doc.XmlContent);
        }

        if (options.GeneratePreview)
        {
            var preview = htmlPreviewService.GeneratePreview(doc.XmlContent, rootLocalName);
            result.PreviewHtml = preview?.Html;
            result.PreviewXsltSource = preview?.XsltSource;
        }

        return result;
    }

    private static string MapDocumentType(string? rootLocalName, string? profileId)
    {
        if (string.Equals(profileId, "EARSIVFATURA", StringComparison.OrdinalIgnoreCase))
        {
            return "e-Arşiv Fatura";
        }

        return rootLocalName switch
        {
            "Invoice" => "e-Fatura",
            "DespatchAdvice" => "e-İrsaliye",
            "ReceiptAdvice" => "e-İrsaliye Yanıtı",
            "ApplicationResponse" => "Uygulama Yanıtı",
            "CreditNote" => "e-Müstahsil / CreditNote",
            _ => rootLocalName ?? "Bilinmeyen XML"
        };
    }

    private static string? FindFirstValue(XElement? root, string localName)
        => root?.Elements().FirstOrDefault(e => e.Name.LocalName == localName)?.Value?.Trim();

    private static string? FindPartyName(XElement? root, string partyWrapperName)
    {
        var party = root?.Elements().FirstOrDefault(e => e.Name.LocalName == partyWrapperName)
            ?.Elements().FirstOrDefault(e => e.Name.LocalName == "Party");
        if (party is null) return null;

        var partyName = party.Elements().FirstOrDefault(e => e.Name.LocalName == "PartyName")
            ?.Elements().FirstOrDefault(e => e.Name.LocalName == "Name")?.Value?.Trim();
        if (!string.IsNullOrWhiteSpace(partyName)) return partyName;

        var person = party.Elements().FirstOrDefault(e => e.Name.LocalName == "Person");
        if (person is null) return null;
        var first = person.Elements().FirstOrDefault(e => e.Name.LocalName == "FirstName")?.Value?.Trim();
        var family = person.Elements().FirstOrDefault(e => e.Name.LocalName == "FamilyName")?.Value?.Trim();
        return $"{first} {family}".Trim();
    }

    private static string? FindPartyId(XElement? root, string partyWrapperName)
    {
        var party = root?.Elements().FirstOrDefault(e => e.Name.LocalName == partyWrapperName)
            ?.Elements().FirstOrDefault(e => e.Name.LocalName == "Party");
        if (party is null) return null;

        return party.Elements().Where(e => e.Name.LocalName == "PartyIdentification")
            .Select(pi => pi.Elements().FirstOrDefault(e => e.Name.LocalName == "ID"))
            .FirstOrDefault(id => id?.Attribute("schemeID")?.Value is "VKN" or "TCKN")
            ?.Value?.Trim();
    }
}
