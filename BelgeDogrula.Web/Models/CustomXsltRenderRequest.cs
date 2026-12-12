using Microsoft.AspNetCore.Http;

namespace BelgeDogrula.Web.Models;

public sealed class CustomXsltRenderRequest
{
    public IFormFile? XmlFile { get; set; }
    public IFormFile? XsltFile { get; set; }
}
