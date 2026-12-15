using System.Net;
using BoxBox.Tests.Support;
using Xunit;

namespace BoxBox.Tests;

public sealed class HealthEndpointTests(IsolatedAppFactory factory) : IClassFixture<IsolatedAppFactory>
{
    [Fact]
    public async Task GetHealthReturnsOkAsync()
    {
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
            new Uri("/health", UriKind.Relative),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
