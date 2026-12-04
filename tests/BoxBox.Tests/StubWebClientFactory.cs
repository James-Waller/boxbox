using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BoxBox.Tests;

/// <summary>
/// Hosts the app with a stub web client in a temporary web root, so tests don't depend on a real web build.
/// </summary>
public sealed class StubWebClientFactory : WebApplicationFactory<Program>
{
    public const string IndexPage = "<!doctype html><title>Stub web client</title>";

    private readonly string _webRoot = Directory.CreateTempSubdirectory("boxbox-wwwroot-").FullName;

    public StubWebClientFactory() => File.WriteAllText(Path.Combine(_webRoot, "index.html"), IndexPage);

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseWebRoot(_webRoot);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && Directory.Exists(_webRoot))
        {
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
