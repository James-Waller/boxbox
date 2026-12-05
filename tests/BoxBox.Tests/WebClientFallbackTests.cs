using System.Net;
using Xunit;

namespace BoxBox.Tests;

public sealed class WebClientFallbackTests(StubWebClientFactory factory)
    : IClassFixture<StubWebClientFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/pit-wall")]
    [InlineData("/factory/laps/3")]
    public async Task GetClientRouteReturnsIndexPageAsync(string path)
    {
        using HttpResponseMessage response = await GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(StubWebClientFactory.IndexPage, await ReadAsync(response));
    }

    [Fact]
    public async Task GetWebManifestReturnsManifestContentTypeAsync()
    {
        using HttpResponseMessage response = await GetAsync("/manifest.webmanifest");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/manifest+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(StubWebClientFactory.WebManifest, await ReadAsync(response));
    }

    [Fact]
    public async Task GetHealthReturnsHealthStatusRatherThanIndexPageAsync()
    {
        using HttpResponseMessage response = await GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await ReadAsync(response));
    }

    [Theory]
    [InlineData("/api/missing")]
    [InlineData("/assets/missing.js")]
    public async Task GetUnknownApiRouteOrFileReturnsNotFoundAsync(string path)
    {
        using HttpResponseMessage response = await GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<HttpResponseMessage> GetAsync(string path)
    {
        using HttpClient client = factory.CreateClient();

        return await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
    }

    private static Task<string> ReadAsync(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
}
