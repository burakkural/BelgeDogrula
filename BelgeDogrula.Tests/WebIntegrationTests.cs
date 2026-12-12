using System.Net;
using System.Net.Http.Json;
using BelgeDogrula.Core.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BelgeDogrula.Tests;

public class WebIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task HomePage_And_PackageInfo_ReturnSuccess()
    {
        var client = factory.CreateClient();

        var homeResp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeResp.StatusCode);

        var pkgResp = await client.GetAsync("/api/package-info");
        Assert.Equal(HttpStatusCode.OK, pkgResp.StatusCode);

        var info = await pkgResp.Content.ReadFromJsonAsync<GibPackageInfo>();
        Assert.NotNull(info);
        Assert.True(info.IsLoaded, info.LoadError);
    }
}
