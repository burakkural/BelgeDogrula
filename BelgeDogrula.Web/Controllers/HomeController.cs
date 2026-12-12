using System.Diagnostics;
using System.Text;
using System.Xml;
using BelgeDogrula.Core.Options;
using BelgeDogrula.Core.Services;
using BelgeDogrula.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BelgeDogrula.Web.Controllers;

public class HomeController(
    GibPackageManager packageManager,
    DocumentValidationOrchestrator orchestrator,
    HtmlPreviewService htmlPreviewService,
    IOptions<ValidationOptions> options,
    ILogger<HomeController> logger) : Controller
{
    private readonly ValidationOptions _options = options.Value;

    public IActionResult Index()
    {
        return View(packageManager.GetPackageInfo());
    }

    [HttpGet("/api/package-info")]
    public IActionResult PackageInfo()
    {
        return Json(packageManager.GetPackageInfo());
    }

    [HttpPost("/api/validate")]
    [RequestSizeLimit(52_428_800)]
    [EnableRateLimiting("validate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validate([FromForm] ValidationRequest request, CancellationToken cancellationToken)
    {
        if (request.File is null || request.File.Length == 0)
        {
            return BadRequest(new { error = "Lütfen doğrulamak için bir XML veya ZIP dosyası seçin." });
        }

        if (request.File.Length > _options.MaxUploadSizeBytes)
        {
            return BadRequest(new { error = "Dosya boyutu 50 MB sınırını aşamaz." });
        }

        var ext = Path.GetExtension(request.File.FileName);
        if (!string.Equals(ext, ".xml", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Yalnızca .xml veya .zip uzantılı dosyalar desteklenmektedir." });
        }

        try
        {
            await using var stream = request.File.OpenReadStream();
            var result = await orchestrator.ValidateAsync(stream, request.File.FileName, request.ToFlags(), cancellationToken);
            return Json(result);
        }
        catch (XmlException ex)
        {
            return BadRequest(new { error = $"Geçersiz XML yapısı (Satır {ex.LineNumber}, Sütun {ex.LinePosition}): {ex.Message}" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidDataException)
        {
            return BadRequest(new { error = "Yüklenen ZIP dosyası bozuk veya okunamıyor." });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Belge doğrulama sırasında beklenmeyen bir hata oluştu.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "Doğrulama sırasında beklenmeyen bir hata oluştu. Lütfen dosyanızı kontrol edip tekrar deneyin." });
        }
    }

    [HttpPost("/api/render-xslt")]
    [RequestSizeLimit(52_428_800)]
    [EnableRateLimiting("validate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RenderXslt([FromForm] CustomXsltRenderRequest request, CancellationToken cancellationToken)
    {
        if (request.XmlFile is null || request.XmlFile.Length == 0)
        {
            return BadRequest(new { error = "Lütfen bir XML belgesi seçin." });
        }

        if (request.XsltFile is null || request.XsltFile.Length == 0)
        {
            return BadRequest(new { error = "Lütfen bir XSLT (.xslt veya .xsl) şablon dosyası seçin." });
        }

        if (request.XmlFile.Length > _options.MaxUploadSizeBytes || request.XsltFile.Length > _options.MaxUploadSizeBytes)
        {
            return BadRequest(new { error = "Dosya boyutu 50 MB sınırını aşamaz." });
        }

        var xmlExt = Path.GetExtension(request.XmlFile.FileName);
        if (!string.Equals(xmlExt, ".xml", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "XML dosyası .xml uzantılı olmalıdır." });
        }

        var xsltExt = Path.GetExtension(request.XsltFile.FileName);
        if (!string.Equals(xsltExt, ".xslt", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(xsltExt, ".xsl", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "XSLT dosyası .xslt veya .xsl uzantılı olmalıdır." });
        }

        try
        {
            var sw = Stopwatch.StartNew();
            string xmlContent;
            string xsltContent;

            using (var xmlReader = new StreamReader(request.XmlFile.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            {
                xmlContent = await xmlReader.ReadToEndAsync(cancellationToken);
            }

            using (var xsltReader = new StreamReader(request.XsltFile.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            {
                xsltContent = await xsltReader.ReadToEndAsync(cancellationToken);
            }

            var html = htmlPreviewService.RenderCustomXslt(xmlContent, xsltContent);
            sw.Stop();

            return Json(new
            {
                html,
                xmlFileName = Path.GetFileName(request.XmlFile.FileName),
                xsltFileName = Path.GetFileName(request.XsltFile.FileName),
                processingTimeMs = sw.ElapsedMilliseconds
            });
        }
        catch (XmlException ex)
        {
            return BadRequest(new { error = $"Geçersiz XML/XSLT yapısı (Satır {ex.LineNumber}, Sütun {ex.LinePosition}): {ex.Message}" });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Özel XSLT dönüşümü başarısız oldu.");
            return BadRequest(new { error = $"HTML dönüştürme hatası: {ex.Message}" });
        }
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
